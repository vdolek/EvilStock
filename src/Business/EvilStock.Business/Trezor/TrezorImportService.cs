using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Api.Contract.Trezor;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Trezor;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Trezor;

internal sealed class TrezorImportService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    TrezorLedger ledger,
    CryptoTransferPairing pairing,
    AnyCoinPurchasePairing purchases,
    ImportRunRecorder runs,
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
                var rows = TrezorExport.Parse(text, InvestmentSelection.FirstDay, PragueCalendar.Today(clock));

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

        if (await this.Import(accountId, exports, started, token) is not { } item)
            return TrezorImportFailure.AccountNotFound;

        await transaction.CommitAsync(token);

        if (item.NewTransactions > 0)
            await runs.AnnounceNewRows(item.ImportRunId);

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

    /// <summary>
    /// The saved upload, or <see langword="null"/> when a delete of the account finished while the upload waited.
    /// </summary>
    private async Task<TrezorImportItem?> Import(Guid accountId, IReadOnlyList<IReadOnlyList<TrezorRow>> exports, DateTime started, CancellationToken token)
    {
        if (!await dbContext.Accounts.AnyAsync(account => account.Id == accountId, token))
            return null;

        var run = runs.Start(DataSource.Trezor, accountId, started);
        var known = await ledger.ListDedupeKeys(accountId, token);

        var booking = TrezorBooking.Book(exports);
        var added = booking.Transactions
            .Where(planned => !known.Contains(planned.DedupeKey))
            .ToList();
        var coins = added.ConvertAll(static transaction => transaction.Coin);
        var (portfolios, newPortfolios) = await ledger.ResolvePortfolios(accountId, coins, token);
        var (assets, newAssets) = await ledger.ResolveAssets(coins, token);

        this.AddTransactions(added, portfolios, assets, run);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var paired = await pairing.Pair(token);
        var bought = await purchases.Pair(accountId, token);
        var warnings = PortuBalances.Negative(await ledger.ListHoldingChanges(accountId, token));

        warnings.AddRange(AnyCoinWarnings.Ambiguous(bought.Ambiguous));
        var outcome = await runs.Finish(run, added.Count, warnings, token);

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
    /// Records the refused upload; the reason names the file, the line and the rule, never the content.
    /// </summary>
    private async Task<TrezorImportRejection> Reject(Guid accountId, DateTime started, string file, TrezorFormatException exception, CancellationToken token)
    {
        await runs.Fail(DataSource.Trezor, accountId, started, string.Create(CultureInfo.InvariantCulture, $"{file}, řádek {exception.Line}: {exception.Reason}"), token);

        logger.LogWarning("Trezor import into account {AccountId} refused at line {Line}", accountId, exception.Line);

        return new TrezorImportRejection(file, exception.Line, exception.Reason);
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
        var file = new string(bare.Where(static character => !char.IsControl(character)).ToArray());

        return file.Length > FileNameMaxLength ? file[..FileNameMaxLength] : file;
    }
}
