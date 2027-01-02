using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Downloads;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Business.Trezor;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Domain.Users;
using EvilBrains.EvilStock.Domain.Wallets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// Each download leaves one run per Trezor account. A network that fails is a warning and keeps its cursors, so the next
/// download reads it from the same place; the others are stored. Addresses are never logged.
/// </summary>
internal sealed class WalletDownloadService(
    ApplicationDbContext dbContext,
    IUserContext userContext,
    IDistributedLock locks,
    IEnumerable<IWalletReader> readers,
    ITrezorLedger ledger,
    ICryptoTransferPairing pairing,
    IAnyCoinPurchasePairing purchases,
    IWalletDownloadSignal signal,
    IImportRunRecorder runs,
    ISourceKeyCipher cipher,
    IOptions<WalletOptions> options,
    TimeProvider clock,
    ILogger<WalletDownloadService> logger) : IWalletDownloadService
{
    private const string UnreadableKeySetting = "šifrovací klíč nasazení, kterým byl klíč účtu uložen";

    private static readonly string TransactionIdColumn = TrezorExport.Columns[4];

    private static readonly TimeSpan NetworkDeadline = TimeSpan.FromMinutes(10);

    public async Task DownloadWallets(WalletDownloadTrigger trigger, CancellationToken token)
    {
        await LockedDownload.Run(locks, LockName.WalletDownload, trigger == WalletDownloadTrigger.Scheduled, this.IsDue, this.DownloadAll, logger, token);
    }

    private async Task DownloadAll(CancellationToken token)
    {
        using var span = Spans.Source.StartActivity("Wallet download");

        signal.MarkRunning(userContext.UserIdOrDefault, value: true);

        try
        {
            var accounts = await dbContext.WalletAddresses
                .Where(static address => address.Account!.Platform == Platform.Trezor)
                .Select(static address => address.AccountId)
                .Distinct()
                .ToListAsync(token);

            foreach (var accountId in accounts)
                await this.Download(accountId, token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            Spans.Fail(span, exception);

            throw;
        }
        finally
        {
            signal.MarkRunning(userContext.UserIdOrDefault, value: false);
        }
    }

    public async Task<WalletDownloadRequestOutcome> RequestWalletDownload(CancellationToken token)
    {
        if (!await dbContext.WalletAddresses.AnyAsync(token))
            return WalletDownloadRequestOutcome.NoAddresses;

        signal.Request(userContext.UserId);

        return WalletDownloadRequestOutcome.Requested;
    }

    public async Task<WalletDownloadStateItem> GetWalletDownloadState(CancellationToken token)
    {
        var networks = await dbContext.WalletAddresses
            .GroupBy(static address => address.Network)
            .Select(static network => network.Count())
            .ToListAsync(token);

        var lastRun = await dbContext.ImportRuns
            .Where(static run => run.Source == DataSource.Blockchain)
            .OrderByDescending(static run => run.Started)
            .ThenByDescending(static run => run.Id)
            .Select(ImportRunItems.FromRun)
            .FirstOrDefaultAsync(token);

        return new WalletDownloadStateItem
        {
            Addresses = networks.Sum(),
            Networks = networks.Count,
            LastRun = lastRun,
            NextDownload = networks.Count > 0 ? lastRun?.Started + options.Value.Interval : null,
            Running = signal.IsRunning(userContext.UserIdOrDefault),
        };
    }

    private static bool IsSourceFailure(Exception exception)
    {
        // An unreachable, refusing or slow source, or an answer of another shape or out of range.
        return exception is HttpRequestException
            or IOException
            or TaskCanceledException { InnerException: TimeoutException }
            or JsonException
            or FormatException
            or NotSupportedException
            or InvalidOperationException
            or ArgumentException
            or OverflowException
            or NullReferenceException;
    }

    private static string Quantity(decimal quantity)
    {
        return quantity.ToString("0.##################", CultureInfo.InvariantCulture);
    }

    private async Task<bool> IsDue(CancellationToken token)
    {
        var since = clock.GetUtcNow().UtcDateTime - options.Value.Interval;

        return !await dbContext.ImportRuns.AnyAsync(run => run.Source == DataSource.Blockchain && run.Started > since, token);
    }

    private async Task Download(Guid accountId, CancellationToken token)
    {
        var started = clock.GetUtcNow().UtcDateTime;
        var stored = await dbContext.WalletAddresses
            .Where(address => address.AccountId == accountId)
            .OrderBy(static address => address.Network)
            .ThenBy(static address => address.Id)
            .Select(static address => new { address.Id, address.Network, address.Address, address.EncryptedKey, address.Cursor })
            .ToListAsync(token);

        var addresses = stored.ConvertAll(address => new StoredAddress(
            address.Id,
            address.Network,
            address.EncryptedKey is { } encrypted ? cipher.DecryptText(encrypted, BitcoinKeys.Associated(address.Id)) : address.Address,
            address.Cursor));

        var (reads, unread) = await this.ReadNetworks(accountId, addresses, token);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // The uploads and downloads of all coin accounts pair transfers together, so they take turns.
        await locks.AcquireForTransaction(LockName.CryptoImport, token);

        var saved = await this.Save(accountId, reads, unread, started, token);

        await transaction.CommitAsync(token);

        if (saved.NewRows > 0)
            await runs.AnnounceNewRows(saved.ImportRunId);

        logger.LogInformation("Wallet download {ImportRunId} of account {AccountId}: {NewRows} new, {WarningCount} warnings", saved.ImportRunId, accountId, saved.NewRows, saved.WarningCount);
    }

    /// <summary>
    /// The reads of each network whose every address could be read, and the networks that could not.
    /// </summary>
    private async Task<NetworkReads> ReadNetworks(Guid accountId, List<StoredAddress> addresses, CancellationToken token)
    {
        var byNetwork = readers.ToDictionary(static reader => reader.Network);
        var reads = new List<AddressRead>();
        var unread = new Unread([], [], [], []);

        foreach (var network in addresses.GroupBy(static address => address.Network))
        {
            if (!byNetwork.TryGetValue(network.Key, out var reader))
            {
                unread.Unsupported.Add(network.Key);

                continue;
            }

            if (await reader.FindMissingSetting(token) is { } setting)
            {
                unread.Unconfigured.Add(new UnconfiguredNetwork(network.Key, setting));

                continue;
            }

            if (network.Any(static address => address.Address is null))
            {
                unread.Unconfigured.Add(new UnconfiguredNetwork(network.Key, UnreadableKeySetting));

                continue;
            }

            var networkReads = new List<AddressRead>();

            using var span = Spans.Source.StartActivity("Read wallet network");

            span?.SetTag("network", network.Key.ToString());
            span?.SetTag("addresses", network.Count());

            // A source that answers slowly page after page does not hold the lock for longer.
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);

            deadline.CancelAfter(NetworkDeadline);

            try
            {
                foreach (var address in network)
                    networkReads.Add(new AddressRead(address.Id, address.Cursor, await reader.Read(address.Address!, address.Cursor, deadline.Token)));

                reads.AddRange(networkReads);
                span?.SetTag("moves", networkReads.Sum(static read => read.Read.Moves.Count));
            }
            catch (Exception exception) when ((IsSourceFailure(exception) || exception is OperationCanceledException) && !token.IsCancellationRequested)
            {
                unread.Failed.Add(network.Key);
                unread.HttpStatuses.Add(SourceFailures.HttpStatus(exception));
                Spans.Fail(span, exception);
                logger.LogWarning(exception, "Wallet download of account {AccountId} could not read {Network}", accountId, network.Key);
            }
        }

        return new NetworkReads(reads, unread);
    }

    private async Task<SavedRun> Save(Guid accountId, List<AddressRead> reads, Unread unread, DateTime started, CancellationToken token)
    {
        var run = runs.Start(DataSource.Blockchain, accountId, started);
        var known = await ledger.ListDedupeKeys(accountId, token);
        var added = reads
            .SelectMany(static read => read.Read.Moves)
            .DistinctBy(static move => move.DedupeKey, StringComparer.Ordinal)
            .Where(move => !known.Contains(move.DedupeKey))
            .ToList();

        this.AddTransactions(added, run, await ledger.ResolvePortfolios(accountId, added.Select(static move => move.Coin), token), await ledger.ResolveAssets(added.Select(static move => move.Coin), token));
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        // A cursor an upload delete reset during the read stays, so the next download reads the address whole.
        foreach (var read in reads)
        {
            await dbContext.WalletAddresses
                .Where(address => address.Id == read.AddressId && address.Cursor == read.StartedCursor)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static address => address.Cursor, read.Read.Cursor), token);
        }

        await pairing.Pair(token);
        var bought = await purchases.Pair(accountId, token);
        var holdings = await ledger.ListHoldingChanges(accountId, token);

        var warnings = unread.Failed.ConvertAll(static network => $"{WalletNetworks.Name(network)}: nepodařilo se přečíst, příští stažení to zkusí znovu");
        warnings.AddRange(unread.Unsupported.Select(static network => $"{WalletNetworks.Name(network)}: tuto síť aplikace zatím nečte"));
        warnings.AddRange(unread.Unconfigured.Select(static network => $"{WalletNetworks.Name(network.Network)}: chybí {network.Setting}, síť se nečte"));
        warnings.AddRange(PortuBalances.Negative(holdings));
        warnings.AddRange(DifferentBalances(reads, holdings));
        warnings.AddRange(AnyCoinWarnings.Ambiguous(bought.Ambiguous));

        var outcome = (reads.Count, unread.Failed.Count, warnings.Count) switch
        {
            (0, > 0, _) => ImportOutcome.Failed,
            (_, _, 0) => ImportOutcome.Succeeded,
            _ => ImportOutcome.SucceededWithWarnings,
        };

        var failed = outcome == ImportOutcome.Failed;

        await runs.FinishWith(
            run,
            outcome,
            added.Count,
            warnings,
            failed ? "Žádnou síť se nepodařilo přečíst." : null,
            failed ? unread.HttpStatuses.Find(static status => status is not null) : null,
            token);

        return new SavedRun(run.Id, added.Count, warnings.Count);
    }

    /// <summary>
    /// Each transaction of the chain is one raw record, which names it as the export's column does.
    /// </summary>
    private void AddTransactions(List<ChainMove> added, ImportRun run, ResolvedNames portfolios, ResolvedNames assets)
    {
        var records = new Dictionary<string, RawRecord>(StringComparer.Ordinal);

        foreach (var move in added)
        {
            if (!records.TryGetValue(move.TransactionId, out var record))
            {
                var content = new Dictionary<string, string>(StringComparer.Ordinal) { [TransactionIdColumn] = move.TransactionId };

                record = new RawRecord { ImportRun = run, Line = records.Count + 1, Content = JsonSerializer.Serialize(content) };
                records[move.TransactionId] = record;
            }

            dbContext.Transactions.Add(new Transaction
            {
                PortfolioId = portfolios.Ids[move.Coin],
                Day = move.Day,
                Kind = move.Kind,
                DedupeKey = move.DedupeKey,
                RawRecord = record,
                Entries = [new Entry { AssetId = assets.Ids[move.Coin], Quantity = move.Quantity }],
            });
        }
    }

    /// <summary>
    /// A coin whose balance on the chain differs from the account's at the end of its last day.
    /// </summary>
    private static IEnumerable<string> DifferentBalances(List<AddressRead> reads, List<HoldingChange> holdings)
    {
        var chain = reads
            .SelectMany(static read => read.Read.Balances)
            .GroupBy(static balance => balance.Coin, StringComparer.Ordinal)
            .OrderBy(static coin => coin.Key, StringComparer.Ordinal);

        foreach (var coin in chain)
        {
            var onChain = coin.Sum(static balance => balance.Quantity);
            var booked = holdings
                .Where(change => string.Equals(change.Portfolio, coin.Key, StringComparison.Ordinal) && string.Equals(change.Symbol, coin.Key, StringComparison.Ordinal))
                .Sum(static change => change.Quantity);

            if (onChain != booked)
                yield return $"{coin.Key}: v evidenci {Quantity(booked)}, na blockchainu {Quantity(onChain)}";
        }
    }

    /// <summary>
    /// An address is null when its stored key cannot be decrypted.
    /// </summary>
    private sealed record StoredAddress(Guid Id, WalletNetwork Network, string? Address, string? Cursor);

    private sealed record AddressRead(Guid AddressId, string? StartedCursor, WalletRead Read);

    private sealed record NetworkReads(List<AddressRead> Reads, Unread Unread);

    private sealed record Unread(List<WalletNetwork> Failed, List<WalletNetwork> Unsupported, List<UnconfiguredNetwork> Unconfigured, List<int?> HttpStatuses);

    private sealed record UnconfiguredNetwork(WalletNetwork Network, string Setting);

    private sealed record SavedRun(Guid ImportRunId, int NewRows, int WarningCount);
}
