using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Api.Contract.Trezor;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Trezor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Trezor;

internal sealed class TrezorImportService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    CryptoTransferPairing pairing,
    AnyCoinPurchasePairing purchases,
    PriceDownloadSignal priceDownloads,
    TimeProvider clock,
    ILogger<TrezorImportService> logger) : ITrezorImportService
{
    private const int FileNameMaxLength = 100;

    public async Task<TrezorImportResult> ImportTrezor(Guid accountId, IReadOnlyList<TrezorFile> files, CancellationToken token)
    {
        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return TrezorImportFailure.AccountNotFound;

        if (platform != Platform.Trezor)
            return TrezorImportFailure.NotTrezorAccount;

        var started = clock.GetUtcNow().UtcDateTime;
        var exports = new List<IReadOnlyList<TrezorRow>>();

        foreach (var file in files)
        {
            using var reader = new StreamReader(file.Content, Encoding.UTF8);

            var text = await reader.ReadToEndAsync(token);

            try
            {
                var rows = TrezorExport.Parse(text, InvestmentHistoryService.FirstDay, PragueCalendar.Today(clock));

                if (exports.Sum(static export => export.Count) + rows.Count > TrezorExport.MaxRows)
                    throw new TrezorFormatException(rows[^1].Line, string.Create(CultureInfo.InvariantCulture, $"Soubory mají dohromady víc než {TrezorExport.MaxRows} řádků."));

                exports.Add(rows);
            }
            catch (TrezorFormatException exception)
            {
                return await this.Reject(accountId, started, FileName(file.Name), exception, token);
            }
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // The uploads of all coin accounts pair transfers together, so they take turns.
        await locks.AcquireForTransaction(LockName.CryptoImport, token);

        var item = await this.Import(accountId, exports, started, token);

        await transaction.CommitAsync(token);

        if (item.NewTransactions > 0)
            await this.AnnounceNewTransactions(item.ImportRunId, token);

        logger.LogInformation(
            "Trezor import {ImportRunId} into account {AccountId} from {Files} files: {NewTransactions} new, {KnownTransactions} known, {PairedTransfers} paired, {WarningCount} warnings",
            item.ImportRunId,
            accountId,
            files.Count,
            item.NewTransactions,
            item.KnownTransactions,
            item.PairedTransfers,
            item.Warnings.Count);

        return item;
    }

    private async Task<TrezorImportItem> Import(Guid accountId, IReadOnlyList<IReadOnlyList<TrezorRow>> exports, DateTime started, CancellationToken token)
    {
        var run = new ImportRun { Source = DataSource.Trezor, AccountId = accountId, Started = started, Finished = started, Outcome = ImportOutcome.Failed };

        dbContext.ImportRuns.Add(run);

        var known = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey != null)
            .Select(static transaction => transaction.DedupeKey!)
            .ToHashSetAsync(StringComparer.Ordinal, token);

        var booking = TrezorBooking.Book(exports);
        var added = booking.Transactions
            .Where(planned => !known.Contains(planned.DedupeKey))
            .ToList();
        var (portfolios, newPortfolios) = await this.ResolvePortfolios(accountId, added, token);
        var (assets, newAssets) = await this.ResolveAssets(added, token);

        this.AddTransactions(added, portfolios, assets, run);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var paired = await pairing.Pair(token);
        var bought = await purchases.Pair(accountId, token);
        var warnings = await this.FindBalanceWarnings(accountId, token);

        warnings.AddRange(AnyCoinWarnings.Ambiguous(bought.Ambiguous));
        var outcome = warnings.Count == 0 ? ImportOutcome.Succeeded : ImportOutcome.SucceededWithWarnings;
        var joined = new StringBuilder();

        // Whole warnings that fit.
        foreach (var warning in warnings.TakeWhile(warning => joined.Length + warning.Length + 1 <= ImportRun.WarningsMaxLength))
            joined.Append(warning).Append('\n');

        await dbContext.ImportRuns
            .Where(importRun => importRun.Id == run.Id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static importRun => importRun.Finished, clock.GetUtcNow().UtcDateTime)
                    .SetProperty(static importRun => importRun.Outcome, outcome)
                    .SetProperty(static importRun => importRun.NewRows, added.Count)
                    .SetProperty(static importRun => importRun.Warnings, warnings.Count == 0 ? null : joined.ToString().TrimEnd('\n')),
                token);

        return new TrezorImportItem
        {
            ImportRunId = run.Id,
            Outcome = outcome,
            NewTransactions = added.Count,
            KnownTransactions = booking.Transactions.Count - added.Count,
            NewPortfolios = newPortfolios,
            NewAssets = newAssets,
            PairedTransfers = paired + bought.Pairs.Count,
            UnpairedTransfers = await this.ListUnpairedTransfers(accountId, token),
            SkippedTokens = booking.SkippedTokens,
            Warnings = warnings,
        };
    }

    private void AddTransactions(IReadOnlyList<TrezorTransaction> added, Dictionary<string, Guid> portfolios, Dictionary<string, Guid> assets, ImportRun run)
    {
        var records = new Dictionary<TrezorRow, RawRecord>(ReferenceEqualityComparer.Instance);

        foreach (var planned in added)
        {
            if (!records.TryGetValue(planned.Row, out var record))
            {
                var columns = TrezorExport.Columns
                    .Zip(planned.Row.Columns)
                    .ToDictionary(static pair => pair.First, static pair => pair.Second, StringComparer.Ordinal);

                record = new RawRecord { ImportRun = run, Line = planned.Row.Line, Content = JsonSerializer.Serialize(columns) };
                records[planned.Row] = record;
            }

            dbContext.Transactions.Add(new Transaction
            {
                PortfolioId = portfolios[planned.Coin],
                Day = planned.Row.Day,
                Kind = planned.Kind,
                Note = planned.Row.Columns[3],
                DedupeKey = planned.DedupeKey,
                RawRecord = record,
                Entries = [new Entry { AssetId = assets[planned.Coin], Quantity = planned.Quantity }],
            });
        }
    }

    /// <summary>
    /// Wakes the price download; the run ends after the commit, so a download that listed its assets before is not
    /// taken for one that saw them.
    /// </summary>
    private async Task AnnounceNewTransactions(Guid importRunId, CancellationToken token)
    {
        await dbContext.ImportRuns
            .Where(run => run.Id == importRunId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Finished, clock.GetUtcNow().UtcDateTime), token);

        priceDownloads.Notify();
    }

    /// <summary>
    /// Records the refused upload; the reason names the file, the line and the rule, never the content.
    /// </summary>
    private async Task<TrezorImportRejection> Reject(Guid accountId, DateTime started, string file, TrezorFormatException exception, CancellationToken token)
    {
        dbContext.ImportRuns.Add(new ImportRun
        {
            Source = DataSource.Trezor,
            AccountId = accountId,
            Started = started,
            Finished = clock.GetUtcNow().UtcDateTime,
            Outcome = ImportOutcome.Failed,
            Error = string.Create(CultureInfo.InvariantCulture, $"{file}, řádek {exception.Line}: {exception.Reason}"),
        });

        await dbContext.SaveChangesAsync(token);

        logger.LogWarning("Trezor import into account {AccountId} refused at line {Line}", accountId, exception.Line);

        return new TrezorImportRejection(file, exception.Line, exception.Reason);
    }

    /// <summary>
    /// The portfolio of each coin the transactions book, created with its first transaction.
    /// </summary>
    private async Task<ResolvedNames> ResolvePortfolios(Guid accountId, IReadOnlyList<TrezorTransaction> transactions, CancellationToken token)
    {
        var names = transactions
            .Select(static transaction => transaction.Coin)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var portfolios = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && names.Contains(portfolio.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Name, static portfolio => portfolio.Id, StringComparer.Ordinal, token);

        var created = names
            .Where(name => !portfolios.ContainsKey(name))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var name in created)
            portfolios[name] = dbContext.Portfolios.Add(new Portfolio { AccountId = accountId, Name = name }).Entity.Id;

        return new ResolvedNames(portfolios, created);
    }

    /// <summary>
    /// Every coin the export books has a Yahoo symbol and is priced in US dollars.
    /// </summary>
    private async Task<ResolvedNames> ResolveAssets(IReadOnlyList<TrezorTransaction> transactions, CancellationToken token)
    {
        var coins = transactions
            .Select(static transaction => transaction.Coin)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var assets = await dbContext.Assets
            .Where(asset => asset.Kind == AssetKind.Crypto && coins.Contains(asset.Symbol))
            .ToDictionaryAsync(static asset => asset.Symbol, static asset => asset.Id, StringComparer.Ordinal, token);

        var created = coins
            .Where(coin => !assets.ContainsKey(coin))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var coin in created)
        {
            assets[coin] = dbContext.Assets
                .Add(new Asset
                {
                    Kind = AssetKind.Crypto,
                    Symbol = coin,
                    QuoteAssetId = Asset.UsdId,
                    PriceSource = PriceSource.Yahoo,
                    PriceSymbol = CryptoPrices.YahooSymbolOrDefault(coin),
                })
                .Entity.Id;
        }

        return new ResolvedNames(assets, created);
    }

    /// <summary>
    /// The first end of a day on which the account holds less than nothing of a coin: a file of the wallet is missing.
    /// </summary>
    private async Task<List<string>> FindBalanceWarnings(Guid accountId, CancellationToken token)
    {
        // Summed here, as a database sum of 18 places may not fit a decimal.
        var entries = await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId)
            .Select(static entry => new HoldingChange(entry.Transaction!.Portfolio!.Name, entry.AssetId, entry.Asset!.Symbol, entry.Transaction.Day, entry.Quantity))
            .ToListAsync(token);
        var changes = entries
            .GroupBy(static change => (change.Portfolio, change.AssetId, change.Symbol, change.Day))
            .Select(static day => new HoldingChange(day.Key.Portfolio, day.Key.AssetId, day.Key.Symbol, day.Key.Day, day.Sum(static change => change.Quantity)))
            .ToList();

        return PortuBalances.Negative(changes);
    }

    private async Task<List<UnpairedTransferItem>> ListUnpairedTransfers(Guid accountId, CancellationToken token)
    {
        return await pairing.Unpaired()
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && !transaction.Confirmed)
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new UnpairedTransferItem
            {
                Day = transaction.Day,
                Portfolio = transaction.Portfolio!.Name,
                Kind = transaction.Kind,
                Symbol = transaction.Entries.Min(static entry => entry.Asset!.Symbol) ?? "",
            })
            .ToListAsync(token);
    }

    /// <summary>
    /// The name of an uploaded file as the user sees it, without a path or control characters.
    /// </summary>
    private static string FileName(string name)
    {
        // A client may send a Windows path, which Path does not split on Linux.
        var bare = Path.GetFileName(name[(name.LastIndexOf('\\', StringComparison.Ordinal) + 1)..]);
        var file = new string([.. bare.Where(static character => !char.IsControl(character))]);

        return file.Length > FileNameMaxLength ? file[..FileNameMaxLength] : file;
    }

    private sealed record ResolvedNames(Dictionary<string, Guid> Ids, List<string> Created);
}
