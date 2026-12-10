using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Revolut;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Revolut;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Revolut;

internal sealed class RevolutImportService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    CryptoTransferPairing pairing,
    PriceDownloadSignal priceDownloads,
    TimeProvider clock,
    ILogger<RevolutImportService> logger) : IRevolutImportService
{
    public async Task<RevolutImportResult> ImportRevolut(Guid accountId, Stream content, CancellationToken token)
    {
        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return RevolutImportFailure.AccountNotFound;

        if (platform != Platform.Revolut)
            return RevolutImportFailure.NotRevolutAccount;

        using var reader = new StreamReader(content, Encoding.UTF8);

        var text = await reader.ReadToEndAsync(token);
        var started = clock.GetUtcNow().UtcDateTime;

        try
        {
            var rows = RevolutStatement.Parse(text, InvestmentHistoryService.FirstDay, PragueCalendar.Today(clock));

            await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

            // The uploads of all coin accounts pair transfers together, so they take turns.
            await locks.AcquireForTransaction(LockName.CryptoImport, token);

            var item = await this.Import(accountId, rows, started, token);

            await transaction.CommitAsync(token);

            if (item.NewRows > 0)
                await this.AnnounceNewRows(item.ImportRunId, token);

            logger.LogInformation(
                "Revolut import {ImportRunId} into account {AccountId}: {NewRows} new, {KnownRows} known, {WarningCount} warnings",
                item.ImportRunId,
                accountId,
                item.NewRows,
                item.KnownRows,
                item.Warnings.Count);

            return item;
        }
        catch (RevolutFormatException exception)
        {
            return await this.Reject(accountId, started, exception, token);
        }
    }

    private async Task<RevolutImportItem> Import(Guid accountId, IReadOnlyList<RevolutRow> rows, DateTime started, CancellationToken token)
    {
        var run = new ImportRun { Source = DataSource.Revolut, AccountId = accountId, Started = started, Finished = started, Outcome = ImportOutcome.Failed };

        dbContext.ImportRuns.Add(run);

        var known = await this.ListKnownRowKeys(accountId, token);
        var newRows = rows.Where(row => !known.Contains(row.Key)).ToList();
        var booking = RevolutBooking.Book(newRows);
        var portfolios = await this.ResolvePortfolios(accountId, booking.Transactions, token);
        var (assets, newAssets) = await this.ResolveAssets(booking.Transactions, token);

        this.AddRows(booking, portfolios, assets, run);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();
        await pairing.Pair(token);

        var warnings = await this.FindBalanceWarnings(accountId, token);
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
                    .SetProperty(static importRun => importRun.NewRows, newRows.Count)
                    .SetProperty(static importRun => importRun.Warnings, warnings.Count == 0 ? null : joined.ToString().TrimEnd('\n')),
                token);

        return new RevolutImportItem
        {
            ImportRunId = run.Id,
            Outcome = outcome,
            NewRows = newRows.Count,
            KnownRows = rows.Count - newRows.Count,
            NewAssets = newAssets.ConvertAll(static asset => asset.Symbol),
            NewAssetsWithoutPriceSource =
            [
                .. newAssets
                    .Where(static asset => asset.PriceSource == PriceSource.None)
                    .Select(static asset => asset.Symbol),
            ],
            Warnings = warnings,
        };
    }

    /// <summary>
    /// The keys of the rows the account's uploads brought and did not take back: of their transactions, and of the
    /// rows kept without one.
    /// </summary>
    private async Task<HashSet<string>> ListKnownRowKeys(Guid accountId, CancellationToken token)
    {
        var dedupeKeys = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey != null)
            .Select(static transaction => transaction.DedupeKey!)
            .ToListAsync(token);

        var sourceKeys = await dbContext.RawRecords
            .Where(record => record.ImportRun!.Source == DataSource.Revolut
                && record.ImportRun.AccountId == accountId
                && record.ImportRun.Deleted == null
                && record.SourceKey != null)
            .Select(static record => record.SourceKey!)
            .ToListAsync(token);

        return [.. dedupeKeys.Concat(sourceKeys).Select(RevolutBooking.RowKey)];
    }

    private void AddRows(RevolutBookingResult booking, Dictionary<string, Guid> portfolios, Dictionary<AssetKey, Asset> assets, ImportRun run)
    {
        var records = new Dictionary<int, RawRecord>();
        var added = new Dictionary<string, Transaction>(StringComparer.Ordinal);

        RawRecord Record(RevolutRow row, string? sourceKey)
        {
            if (!records.TryGetValue(row.Line, out var record))
            {
                var columns = RevolutStatement.Columns
                    .Zip(row.Columns)
                    .ToDictionary(static pair => pair.First, static pair => pair.Second, StringComparer.Ordinal);

                record = new RawRecord { ImportRun = run, Line = row.Line, Content = JsonSerializer.Serialize(columns), SourceKey = sourceKey };
                records[row.Line] = record;
            }

            return record;
        }

        foreach (var row in booking.Unbooked)
            dbContext.RawRecords.Add(Record(row, row.Key));

        foreach (var planned in booking.Transactions)
        {
            added[planned.DedupeKey] = dbContext.Transactions.Add(new Transaction
            {
                PortfolioId = portfolios[planned.Portfolio],
                Day = planned.Row.Day,
                Kind = planned.Kind,
                Note = planned.Row.Columns[1],
                DedupeKey = planned.DedupeKey,
                RawRecord = Record(planned.Row, sourceKey: null),
                TransferOutTransaction = planned.TransferOutKey is { } transferOutKey ? added[transferOutKey] : null,
                Entries =
                [
                    .. planned.Entries.Select(entry => new Entry
                    {
                        AssetId = assets[new AssetKey(entry.Currency ? AssetKind.Currency : AssetKind.Crypto, entry.Symbol)].Id,
                        Quantity = entry.Quantity,
                    }),
                ],
            }).Entity;
        }
    }

    /// <summary>
    /// Wakes the price download; the run ends after the commit, so a download that listed its assets before is not
    /// taken for one that saw them.
    /// </summary>
    private async Task AnnounceNewRows(Guid importRunId, CancellationToken token)
    {
        await dbContext.ImportRuns
            .Where(run => run.Id == importRunId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Finished, clock.GetUtcNow().UtcDateTime), token);

        priceDownloads.Notify();
    }

    /// <summary>
    /// Records the refused file; the reason names the line and the rule, never the content.
    /// </summary>
    private async Task<RevolutImportRejection> Reject(Guid accountId, DateTime started, RevolutFormatException exception, CancellationToken token)
    {
        dbContext.ChangeTracker.Clear();
        dbContext.ImportRuns.Add(new ImportRun
        {
            Source = DataSource.Revolut,
            AccountId = accountId,
            Started = started,
            Finished = clock.GetUtcNow().UtcDateTime,
            Outcome = ImportOutcome.Failed,
            Error = string.Create(CultureInfo.InvariantCulture, $"Řádek {exception.Line}: {exception.Reason}"),
        });

        await dbContext.SaveChangesAsync(token);

        logger.LogWarning("Revolut import into account {AccountId} refused at line {Line}", accountId, exception.Line);

        return new RevolutImportRejection(exception.Line, exception.Reason);
    }

    /// <summary>
    /// The portfolio of each coin the transactions book, created with its first transaction.
    /// </summary>
    private async Task<Dictionary<string, Guid>> ResolvePortfolios(Guid accountId, IReadOnlyList<RevolutTransaction> transactions, CancellationToken token)
    {
        var names = transactions
            .Select(static transaction => transaction.Portfolio)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var portfolios = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && names.Contains(portfolio.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Name, static portfolio => portfolio.Id, StringComparer.Ordinal, token);

        foreach (var name in names.Where(name => !portfolios.ContainsKey(name)))
            portfolios[name] = dbContext.Portfolios.Add(new Portfolio { AccountId = accountId, Name = name }).Entity.Id;

        return portfolios;
    }

    /// <summary>
    /// A new currency is priced by ČNB. A new coin is priced in US dollars by Yahoo where its symbol is listed, otherwise
    /// it has no price source and is valued in the currency of its first trade.
    /// </summary>
    private async Task<ResolvedAssets> ResolveAssets(IReadOnlyList<RevolutTransaction> transactions, CancellationToken token)
    {
        var entries = transactions
            .SelectMany(static transaction => transaction.Entries)
            .ToList();
        var currencies = entries
            .Where(static entry => entry.Currency)
            .Select(static entry => entry.Symbol)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var coins = entries
            .Where(static entry => !entry.Currency)
            .Select(static entry => entry.Symbol)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existing = await dbContext.Assets
            .Where(asset => (asset.Kind == AssetKind.Currency && currencies.Contains(asset.Symbol)) || (asset.Kind == AssetKind.Crypto && coins.Contains(asset.Symbol)))
            .ToListAsync(token);

        var assets = existing.ToDictionary(static asset => new AssetKey(asset.Kind, asset.Symbol));
        var created = new List<Asset>();

        foreach (var currency in currencies.Where(currency => !assets.ContainsKey(new AssetKey(AssetKind.Currency, currency))))
        {
            var asset = dbContext.Assets
                .Add(new Asset { Kind = AssetKind.Currency, Symbol = currency, QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Cnb, PriceSymbol = currency })
                .Entity;

            assets[new AssetKey(AssetKind.Currency, currency)] = asset;
            created.Add(asset);
        }

        var tradeCurrencies = TradeCurrencies(transactions);

        foreach (var coin in coins.Where(coin => !assets.ContainsKey(new AssetKey(AssetKind.Crypto, coin))))
        {
            var yahoo = CryptoPrices.YahooSymbolOrDefault(coin);
            var quote = tradeCurrencies.TryGetValue(coin, out var tradeCurrency) ? assets[new AssetKey(AssetKind.Currency, tradeCurrency)].Id : Asset.CzkId;

            var asset = dbContext.Assets
                .Add(new Asset
                {
                    Kind = AssetKind.Crypto,
                    Symbol = coin,
                    QuoteAssetId = yahoo is null ? quote : Asset.UsdId,
                    PriceSource = yahoo is null ? PriceSource.None : PriceSource.Yahoo,
                    PriceSymbol = yahoo,
                })
                .Entity;

            assets[new AssetKey(AssetKind.Crypto, coin)] = asset;
            created.Add(asset);
        }

        return new ResolvedAssets(assets, created);
    }

    /// <summary>
    /// The currency of each coin's first trade.
    /// </summary>
    private static Dictionary<string, string> TradeCurrencies(IReadOnlyList<RevolutTransaction> transactions)
    {
        var currencies = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var transaction in transactions)
        {
            if (transaction.Entries.FirstOrDefault(static entry => entry.Currency) is not { } cash)
                continue;

            foreach (var entry in transaction.Entries.Where(static entry => !entry.Currency))
                currencies.TryAdd(entry.Symbol, cash.Symbol);
        }

        return currencies;
    }

    /// <summary>
    /// The first end of a day on which the account holds less than nothing of a coin, and cash left over, which the
    /// account never holds.
    /// </summary>
    private async Task<List<string>> FindBalanceWarnings(Guid accountId, CancellationToken token)
    {
        var changes = await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId)
            .GroupBy(static entry => new { Portfolio = entry.Transaction!.Portfolio!.Name, entry.AssetId, entry.Asset!.Symbol, entry.Asset.Kind, entry.Transaction.Day })
            .Select(static group => new { group.Key.Kind, Change = new HoldingChange(group.Key.Portfolio, group.Key.AssetId, group.Key.Symbol, group.Key.Day, group.Sum(static entry => entry.Quantity)) })
            .ToListAsync(token);

        var cash = changes
            .Where(static change => change.Kind == AssetKind.Currency)
            .GroupBy(static change => change.Change.Symbol)
            .Where(static currency => currency.Sum(static change => change.Change.Quantity) != 0)
            .Select(static currency => $"Hotovost {currency.Key} není nulová");

        return
        [
            .. PortuBalances.Negative([.. changes.Where(static change => change.Kind != AssetKind.Currency).Select(static change => change.Change)]),
            .. cash.Order(StringComparer.Ordinal),
        ];
    }

    private readonly record struct AssetKey(AssetKind Kind, string Symbol);

    private sealed record ResolvedAssets(Dictionary<AssetKey, Asset> Assets, List<Asset> Created);
}
