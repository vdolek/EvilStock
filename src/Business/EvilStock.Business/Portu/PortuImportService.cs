using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Portu;

internal sealed class PortuImportService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    PriceDownloadSignal priceDownloads,
    TimeProvider clock,
    ILogger<PortuImportService> logger) : IPortuImportService
{
    public async Task<PortuImportResult> ImportPortu(Guid accountId, Stream content, CancellationToken token)
    {
        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return PortuImportFailure.AccountNotFound;

        if (platform != Platform.Portu)
            return PortuImportFailure.NotPortuAccount;

        using var reader = new StreamReader(content, Encoding.UTF8);

        var text = await reader.ReadToEndAsync(token);
        var started = clock.GetUtcNow().UtcDateTime;

        try
        {
            var rows = PortuCsv.Parse(text, InvestmentHistoryService.FirstDay, PragueCalendar.Today(clock));

            await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

            // The imports of all Portu accounts pair transfers together, so they take turns.
            await locks.AcquireForTransaction(LockName.PortuImport, token);

            var item = await this.Import(accountId, rows, started, token);

            await transaction.CommitAsync(token);

            if (item.NewTransactions > 0)
                await this.AnnounceNewTransactions(item.ImportRunId, token);

            logger.LogInformation(
                "Portu import {ImportRunId} into account {AccountId}: {NewTransactions} new, {KnownTransactions} known, {WarningCount} warnings",
                item.ImportRunId,
                accountId,
                item.NewTransactions,
                item.KnownTransactions,
                item.Warnings.Count);

            return item;
        }
        catch (PortuFormatException exception)
        {
            return await this.Reject(accountId, started, exception, token);
        }
    }

    private static List<Entry> CreateEntries(PortuRow row, Dictionary<AssetKey, Asset> assets)
    {
        var cash = new Entry { AssetId = assets[new AssetKey(AssetKind.Currency, row.Currency)].Id, Quantity = row.Value };

        if (row is not { Symbol: { } symbol, Quantity: { } quantity })
            return [cash];

        var fund = assets[new AssetKey(AssetKind.Fund, symbol)].Id;

        // A transfer moves units and leaves the cash where it is.
        return row.Kind switch
        {
            TransactionKind.Buy => [new Entry { AssetId = fund, Quantity = quantity }, cash],
            TransactionKind.Sell => [new Entry { AssetId = fund, Quantity = -quantity }, cash],
            TransactionKind.TransferIn => [new Entry { AssetId = fund, Quantity = quantity }],
            TransactionKind.TransferOut => [new Entry { AssetId = fund, Quantity = -quantity }],
            TransactionKind.Deposit or TransactionKind.Withdrawal or TransactionKind.CurrencyExchange or TransactionKind.Dividend
                or TransactionKind.CapitalReturn or TransactionKind.Fee => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    private async Task<PortuImportItem> Import(Guid accountId, IReadOnlyList<PortuRow> rows, DateTime started, CancellationToken token)
    {
        var run = new ImportRun { Source = DataSource.Portu, AccountId = accountId, Started = started, Finished = started, Outcome = ImportOutcome.Failed };

        dbContext.ImportRuns.Add(run);

        var (portfolios, newPortfolios) = await this.ResolvePortfolios(accountId, rows, token);
        var (assets, newAssets) = await this.ResolveAssets(rows, token);

        var known = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey != null)
            .Select(static transaction => new KnownRow(transaction.PortfolioId, transaction.DedupeKey!))
            .ToListAsync(token);

        var newRows = PortuImport.NewRows(rows, portfolios, known);

        this.AddTransactions(newRows, portfolios, assets, run);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var paired = await this.PairTransfers(token);
        var unpaired = await this.ListUnpairedTransfers(token);
        var warnings = await this.FindNegativeBalances(accountId, token);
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

        return new PortuImportItem
        {
            ImportRunId = run.Id,
            Outcome = outcome,
            NewTransactions = newRows.Count,
            KnownTransactions = rows.Count - newRows.Count,
            NewPortfolios = newPortfolios,
            NewAssets = newAssets.ConvertAll(static asset => asset.Symbol),
            NewAssetsWithoutPriceSource =
            [
                .. newAssets
                    .Where(static asset => asset.PriceSource == PriceSource.None)
                    .Select(static asset => asset.Symbol),
            ],
            PairedTransfers = paired,
            UnpairedTransfers = unpaired,
            Warnings = warnings,
        };
    }

    private void AddTransactions(List<PortuRow> rows, Dictionary<string, Guid> portfolios, Dictionary<AssetKey, Asset> assets, ImportRun run)
    {
        foreach (var row in rows)
        {
            var columns = PortuCsv.Columns
                .Zip(row.Columns)
                .ToDictionary(static pair => pair.First, static pair => pair.Second, StringComparer.Ordinal);
            var content = JsonSerializer.Serialize(columns);

            dbContext.Transactions.Add(new Transaction
            {
                PortfolioId = portfolios[row.Portfolio],
                Day = row.Day,
                Kind = row.Kind,
                Note = row.Type,
                DedupeKey = row.DedupeKey,
                RawRecord = new RawRecord { ImportRun = run, Line = row.Line, Content = content },
                Entries = CreateEntries(row, assets),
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
    /// Records the refused file; the reason names the line and the rule, never the content.
    /// </summary>
    private async Task<PortuImportRejection> Reject(Guid accountId, DateTime started, PortuFormatException exception, CancellationToken token)
    {
        dbContext.ChangeTracker.Clear();
        dbContext.ImportRuns.Add(new ImportRun
        {
            Source = DataSource.Portu,
            AccountId = accountId,
            Started = started,
            Finished = clock.GetUtcNow().UtcDateTime,
            Outcome = ImportOutcome.Failed,
            Error = string.Create(CultureInfo.InvariantCulture, $"Řádek {exception.Line}: {exception.Reason}"),
        });

        await dbContext.SaveChangesAsync(token);

        logger.LogWarning("Portu import into account {AccountId} refused at line {Line}", accountId, exception.Line);

        return new PortuImportRejection(exception.Line, exception.Reason);
    }

    /// <summary>
    /// A portfolio is found by its name among every Portu account; one of another account refuses the file.
    /// </summary>
    private async Task<ResolvedPortfolios> ResolvePortfolios(Guid accountId, IReadOnlyList<PortuRow> rows, CancellationToken token)
    {
        var names = rows
            .Select(static row => row.Portfolio)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var existing = await dbContext.Portfolios
            .Where(portfolio => portfolio.Account!.Platform == Platform.Portu && names.Contains(portfolio.Name))
            .Select(static portfolio => new PortuPortfolio(portfolio.Id, portfolio.AccountId, portfolio.Name))
            .ToListAsync(token);

        var created = PortuImport.MissingPortfolios(accountId, rows, existing);
        var ids = existing.ToDictionary(static portfolio => portfolio.Name, static portfolio => portfolio.Id, StringComparer.Ordinal);

        foreach (var name in created)
        {
            var portfolio = new Portfolio { AccountId = accountId, Name = name };

            dbContext.Portfolios.Add(portfolio);
            ids[name] = portfolio.Id;
        }

        return new ResolvedPortfolios(ids, created);
    }

    /// <summary>
    /// A new currency is priced by ČNB; a new fund in the currency of its first trade, by Yahoo where Yahoo carries it.
    /// </summary>
    private async Task<ResolvedAssets> ResolveAssets(IReadOnlyList<PortuRow> rows, CancellationToken token)
    {
        var currencies = rows
            .Select(static row => row.Currency)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var funds = rows
            .Where(static row => row.Quantity is not null)
            .OrderBy(static row => row.Day)
            .DistinctBy(static row => row.Symbol, StringComparer.Ordinal)
            .ToList();

        var symbols = funds.ConvertAll(static row => row.Symbol!);

        var existing = await dbContext.Assets
            .Where(asset => (asset.Kind == AssetKind.Currency && currencies.Contains(asset.Symbol)) || (asset.Kind == AssetKind.Fund && symbols.Contains(asset.Symbol)))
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

        foreach (var fund in funds.Where(fund => !assets.ContainsKey(new AssetKey(AssetKind.Fund, fund.Symbol!))))
        {
            var yahoo = PortuSymbols.YahooSymbolOrDefault(fund.Symbol!);

            var asset = dbContext.Assets
                .Add(new Asset
                {
                    Kind = AssetKind.Fund,
                    Symbol = fund.Symbol!,
                    Isin = fund.Isin,
                    QuoteAssetId = assets[new AssetKey(AssetKind.Currency, fund.Currency)].Id,
                    PriceSource = yahoo is null ? PriceSource.None : PriceSource.Yahoo,
                    PriceSymbol = yahoo,
                })
                .Entity;

            assets[new AssetKey(AssetKind.Fund, fund.Symbol!)] = asset;
            created.Add(asset);
        }

        return new ResolvedAssets(assets, created);
    }

    /// <summary>
    /// Pairs the transfers of every Portu account; answers the pairs made.
    /// </summary>
    private async Task<int> PairTransfers(CancellationToken token)
    {
        var transfers = await this.UnpairedPortuTransfers()
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new PortuTransfer(
                transaction.Id,
                transaction.Kind,
                transaction.Day,
                transaction.Portfolio!.Name,
                transaction.Note,
                transaction.Entries
                    .Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity))
                    .ToList()))
            .ToListAsync(token);

        var pairs = PortuTransfers.Pair(transfers);

        foreach (var pair in pairs)
        {
            await dbContext.Transactions
                .Where(transaction => transaction.Id == pair.TransferInId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.TransferOutTransactionId, pair.TransferOutId), token);
        }

        return pairs.Count;
    }

    private async Task<List<UnpairedTransferItem>> ListUnpairedTransfers(CancellationToken token)
    {
        // A Portu transfer moves one asset.
        var transfers = await this.UnpairedPortuTransfers()
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new UnpairedTransferItem
            {
                Day = transaction.Day,
                Portfolio = transaction.Portfolio!.Name,
                Kind = transaction.Kind,
                Symbol = transaction.Entries
                    .Select(static entry => entry.Asset!.Symbol)
                    .First(),
                Counterparty = transaction.Note,
            })
            .ToListAsync(token);

        // The note is the type of the row, which names the counterparty.

        return transfers.ConvertAll(static transfer => transfer with { Counterparty = PortuCsv.CounterpartyOrDefault(transfer.Counterparty ?? "") });
    }

    private IQueryable<Transaction> UnpairedPortuTransfers()
    {
        return dbContext.Transactions
            .Where(static transaction => transaction.Portfolio!.Account!.Platform == Platform.Portu)
            .Where(transaction => (transaction.Kind == TransactionKind.TransferIn && transaction.TransferOutTransactionId == null)
                || (transaction.Kind == TransactionKind.TransferOut && !dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id)));
    }

    /// <summary>
    /// The first end of a day on which a portfolio of the account holds less than nothing of a fund. Cash is left out:
    /// Portu settles currency swaps and forwards days after the trades they fund.
    /// </summary>
    private async Task<List<string>> FindNegativeBalances(Guid accountId, CancellationToken token)
    {
        var changes = await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId && entry.Asset!.Kind != AssetKind.Currency)
            .GroupBy(static entry => new { Portfolio = entry.Transaction!.Portfolio!.Name, entry.AssetId, entry.Asset!.Symbol, entry.Transaction.Day })
            .Select(static group => new HoldingChange(group.Key.Portfolio, group.Key.AssetId, group.Key.Symbol, group.Key.Day, group.Sum(static entry => entry.Quantity)))
            .ToListAsync(token);

        return PortuBalances.Negative(changes);
    }

    private readonly record struct AssetKey(AssetKind Kind, string Symbol);

    private sealed record ResolvedPortfolios(Dictionary<string, Guid> Ids, List<string> Created);

    private sealed record ResolvedAssets(Dictionary<AssetKey, Asset> Assets, List<Asset> Created);
}
