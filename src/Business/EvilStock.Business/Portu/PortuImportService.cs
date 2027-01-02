using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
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
    IPortuTransferPairing pairing,
    IImportRunRecorder runs,
    TimeProvider clock,
    ILogger<PortuImportService> logger) : IPortuImportService
{
    public async Task<PortuImportResult> ImportPortu(Guid accountId, Stream content, bool acceptMissing, CancellationToken token)
    {
        var account = await AccountUploads.Check(dbContext, accountId, Platform.Portu, token);

        if (account == UploadAccount.NotFound)
            return PortuImportFailure.AccountNotFound;

        if (account == UploadAccount.OtherPlatform)
            return PortuImportFailure.NotPortuAccount;

        using var reader = new StreamReader(content, Encoding.UTF8);

        var text = await reader.ReadToEndAsync(token);
        var started = clock.GetUtcNow().UtcDateTime;

        try
        {
            var rows = PortuCsv.Parse(text, InvestmentSelection.FirstDay, PragueCalendar.Today(clock));

            // The imports of all Portu accounts pair transfers together, so they take turns.
            await using var transaction = await AccountUploads.BeginLocked(dbContext, locks, LockName.PortuImport, accountId, token);

            if (transaction is null)
                return PortuImportFailure.AccountNotFound;

            var result = await this.Import(accountId, rows, acceptMissing, started, token);

            // Nothing is committed without the confirmation.
            if (result is not PortuImportItem item)
                return result;

            await transaction.CommitAsync(token);

            if (item.NewTransactions > 0)
                await runs.AnnounceNewRows(item.ImportRunId);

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
                or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.Interest or TransactionKind.StockSplit or TransactionKind.Reward
                or TransactionKind.Exchange or TransactionKind.Vesting or TransactionKind.StakingReward => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    private async Task<PortuImportResult> Import(Guid accountId, IReadOnlyList<PortuRow> rows, bool acceptMissing, DateTime started, CancellationToken token)
    {
        var (portfolios, newPortfolios) = await this.ResolvePortfolios(accountId, rows, token);

        var known = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey != null)
            .Select(static transaction => new KnownRow(transaction.Id, transaction.PortfolioId, transaction.DedupeKey!, transaction.Day))
            .ToListAsync(token);

        var newRows = PortuImport.NewRows(rows, portfolios, known);

        if (!acceptMissing && PortuImport.MissingRows(rows, portfolios, known) is { Count: > 0 } missing)
            return await this.AskToConfirm(missing, newRows.Count, token);

        var run = runs.Start(DataSource.Portu, accountId, started);
        var (assets, newAssets) = await this.ResolveAssets(rows, token);

        this.AddTransactions(newRows, portfolios, assets, run);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var paired = await pairing.Pair(token);
        var unpaired = await this.ListUnpairedTransfers(token);
        var warnings = await this.FindNegativeBalances(accountId, token);
        var outcome = await runs.Finish(run, newRows.Count, warnings, token);

        return new PortuImportItem
        {
            ImportRunId = run.Id,
            Outcome = outcome,
            NewTransactions = newRows.Count,
            KnownTransactions = rows.Count - newRows.Count,
            NewPortfolios = newPortfolios,
            NewAssets = newAssets.ConvertAll(static asset => asset.Symbol),
            NewAssetsWithoutPriceSource = newAssets
                .Where(static asset => asset.PriceSource == PriceSource.None)
                .Select(static asset => asset.Symbol)
                .ToArray(),
            PairedTransfers = paired,
            UnpairedTransfers = unpaired,
            Warnings = warnings,
        };
    }

    /// <summary>
    /// How many stored rows the file lacks, and the oldest of them.
    /// </summary>
    private async Task<PortuImportConfirmationItem> AskToConfirm(List<KnownRow> missing, int newRows, CancellationToken token)
    {
        var ids = missing.ConvertAll(static row => row.TransactionId);

        var shown = await dbContext.Transactions
            .Where(transaction => ids.Contains(transaction.Id))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Take(PortuImportConfirmationItem.ShownRows)
            .Select(static transaction => new PortuMissingRowItem
            {
                Day = transaction.Day,
                Kind = transaction.Kind,
                Portfolio = transaction.Portfolio!.Name,
                Symbol = transaction.SubjectAssetId != null
                    ? transaction.SubjectAsset!.Symbol
                    : transaction.Entries
                        .Where(static entry => entry.Asset!.Kind != AssetKind.Currency)
                        .Select(static entry => entry.Asset!.Symbol)
                        .FirstOrDefault(),
                Quantity = transaction.Entries
                    .Where(static entry => entry.Asset!.Kind != AssetKind.Currency)
                    .Select(static entry => (decimal?)Math.Abs(entry.Quantity))
                    .FirstOrDefault(),
                Amount = transaction.Entries
                    .Where(static entry => entry.Asset!.Kind == AssetKind.Currency)
                    .Select(static entry => (decimal?)entry.Quantity)
                    .FirstOrDefault(),
                Currency = transaction.Entries
                    .Where(static entry => entry.Asset!.Kind == AssetKind.Currency)
                    .Select(static entry => entry.Asset!.Symbol)
                    .FirstOrDefault(),
            })
            .ToListAsync(token);

        return new PortuImportConfirmationItem { MissingRows = missing.Count, Missing = shown, NewRows = newRows };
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
                SubjectAssetId = SubjectAsset(row, assets),
                GrossAmount = row.Kind == TransactionKind.Dividend ? row.Gross : null,
                GrossAssetId = row is { Kind: TransactionKind.Dividend, Gross: not null } ? assets[new AssetKey(AssetKind.Currency, row.Currency)].Id : null,
                RawRecord = new RawRecord { ImportRun = run, Line = row.Line, Content = content },
                Entries = CreateEntries(row, assets),
            });
        }
    }

    /// <summary>
    /// The fund a dividend or a return of capital comes from, or none where the fund is not held.
    /// </summary>
    private static Guid? SubjectAsset(PortuRow row, Dictionary<AssetKey, Asset> assets)
    {
        if (row.Kind is not (TransactionKind.Dividend or TransactionKind.CapitalReturn) || row.Symbol is null)
            return null;

        return assets.GetValueOrDefault(new AssetKey(AssetKind.Fund, row.Symbol))?.Id;
    }

    /// <summary>
    /// Records the refused file; the reason names the line and the rule, never the content.
    /// </summary>
    private async Task<PortuImportRejection> Reject(Guid accountId, DateTime started, PortuFormatException exception, CancellationToken token)
    {
        await runs.Fail(DataSource.Portu, accountId, started, string.Create(CultureInfo.InvariantCulture, $"Řádek {exception.Line}: {exception.Reason}"), httpStatus: null, token);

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

        var symbols = funds
            .Select(static row => row.Symbol!)
            .Concat(rows.Where(static row => row.Kind is TransactionKind.Dividend or TransactionKind.CapitalReturn && row.Symbol is not null).Select(static row => row.Symbol!))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var resolved = await CurrencyAssets.Resolve(dbContext, currencies, token);

        var existing = await dbContext.Assets
            .Where(asset => asset.Kind == AssetKind.Fund && symbols.Contains(asset.Symbol))
            .ToListAsync(token);

        var assets = existing
            .Concat(resolved.Assets.Values)
            .ToDictionary(static asset => new AssetKey(asset.Kind, asset.Symbol));
        var created = resolved.Created.ToList();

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

    private async Task<List<UnpairedTransferItem>> ListUnpairedTransfers(CancellationToken token)
    {
        // A Portu transfer moves one asset.
        var transfers = await pairing.Unpaired()
            .Where(static transaction => !transaction.Confirmed)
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
