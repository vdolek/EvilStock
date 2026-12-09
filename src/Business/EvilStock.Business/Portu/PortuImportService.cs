using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Data.Locks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Portu;

internal sealed class PortuImportService(ApplicationDbContext dbContext, IDistributedLock locks, TimeProvider clock, ILogger<PortuImportService> logger) : IPortuImportService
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
            // The reason names the line and the rule, never the content.
            dbContext.ChangeTracker.Clear();
            dbContext.ImportRuns.Add(new ImportRun
            {
                Source = DataSource.Portu,
                AccountId = accountId,
                Started = started,
                Finished = clock.GetUtcNow().UtcDateTime,
                Outcome = ImportOutcome.Failed,
                Error = exception.Message[..Math.Min(exception.Message.Length, ImportRun.ErrorMaxLength)],
            });

            await dbContext.SaveChangesAsync(token);

            logger.LogWarning("Portu import into account {AccountId} refused at line {Line}", accountId, exception.Line);

            return new PortuImportRejection(exception.Line, exception.Reason);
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
            .Select(static transaction => new { transaction.PortfolioId, transaction.DedupeKey })
            .ToListAsync(token);

        var knownKeys = known
            .Select(static transaction => (transaction.PortfolioId, transaction.DedupeKey!))
            .ToHashSet();

        var newRows = rows
            .Where(row => !knownKeys.Contains((portfolios[row.Portfolio], row.DedupeKey)))
            .ToList();

        this.AddTransactions(newRows, portfolios, assets, run);
        await this.AddTradePrices(newRows, assets, token);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var (paired, unpaired) = await this.PairTransfers(token);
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
            NewAssets = newAssets,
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
            .Select(static portfolio => new { portfolio.Id, portfolio.AccountId, portfolio.Name })
            .ToListAsync(token);

        if (existing.Find(portfolio => portfolio.AccountId != accountId) is { } foreign)
        {
            var line = rows.First(row => string.Equals(row.Portfolio, foreign.Name, StringComparison.Ordinal)).Line;

            throw new PortuFormatException(line, "Portfolio tohoto názvu patří jinému účtu Portu.");
        }

        var ids = existing.ToDictionary(static portfolio => portfolio.Name, static portfolio => portfolio.Id, StringComparer.Ordinal);
        var created = names.FindAll(name => !ids.ContainsKey(name));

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
        var created = new List<string>();

        foreach (var currency in currencies.Where(currency => !assets.ContainsKey(new AssetKey(AssetKind.Currency, currency))))
        {
            assets[new AssetKey(AssetKind.Currency, currency)] = dbContext.Assets
                .Add(new Asset { Kind = AssetKind.Currency, Symbol = currency, QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Cnb, PriceSymbol = currency })
                .Entity;
            created.Add(currency);
        }

        foreach (var fund in funds.Where(fund => !assets.ContainsKey(new AssetKey(AssetKind.Fund, fund.Symbol!))))
        {
            var yahoo = PortuSymbols.YahooSymbolOrDefault(fund.Symbol!);

            assets[new AssetKey(AssetKind.Fund, fund.Symbol!)] = dbContext.Assets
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
            created.Add(fund.Symbol!);
        }

        return new ResolvedAssets(assets, created);
    }

    /// <summary>
    /// A fund no source prices takes the price of its trades on the days that have none.
    /// </summary>
    private async Task AddTradePrices(List<PortuRow> rows, Dictionary<AssetKey, Asset> assets, CancellationToken token)
    {
        var trades = rows
            .Where(row => row is { Symbol: { } symbol, Quantity: { }, Price: { } }
                && assets[new AssetKey(AssetKind.Fund, symbol)] is { PriceSource: PriceSource.None } fund
                && fund.QuoteAssetId == assets[new AssetKey(AssetKind.Currency, row.Currency)].Id)
            .Select(row => new Price { AssetId = assets[new AssetKey(AssetKind.Fund, row.Symbol!)].Id, Day = row.Day, Close = row.Price!.Value })
            .DistinctBy(static price => (price.AssetId, price.Day))
            .ToList();

        var assetIds = trades
            .Select(static price => price.AssetId)
            .Distinct()
            .ToList();

        var stored = await dbContext.Prices
            .Where(price => assetIds.Contains(price.AssetId))
            .Select(static price => new { price.AssetId, price.Day })
            .ToListAsync(token);

        var storedDays = stored
            .Select(static price => (price.AssetId, price.Day))
            .ToHashSet();

        dbContext.Prices.AddRange(trades.Where(price => !storedDays.Contains((price.AssetId, price.Day))));
    }

    /// <summary>
    /// Pairs a transfer out with a transfer in of the same day, asset and opposite quantity whose portfolios name each
    /// other; answers the pairs made and the transfers left.
    /// </summary>
    private async Task<TransferPairing> PairTransfers(CancellationToken token)
    {
        var transfers = await dbContext.Transactions
            .Where(static transaction => transaction.Portfolio!.Account!.Platform == Platform.Portu)
            .Where(transaction => (transaction.Kind == TransactionKind.TransferIn && transaction.TransferOutTransactionId == null)
                || (transaction.Kind == TransactionKind.TransferOut && !dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id)))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new { transaction.Id, transaction.Kind, transaction.Day, transaction.Note, Portfolio = transaction.Portfolio!.Name })
            .ToListAsync(token);

        var transferIds = transfers.ConvertAll(static transfer => transfer.Id);

        var transferEntries = await dbContext.Entries
            .Where(entry => transferIds.Contains(entry.TransactionId))
            .ToListAsync(token);

        // An import writes a transfer of one asset; another shape is left unpaired.
        var entries = transferEntries
            .GroupBy(static entry => entry.TransactionId)
            .Where(static group => group
                .Take(2)
                .Count() == 1)
            .ToDictionary(static group => group.Key, static group => group.Single());

        // An in is found by its day, asset, quantity and the two portfolios.
        var ins = transfers
            .Where(transfer => transfer.Kind == TransactionKind.TransferIn && entries.ContainsKey(transfer.Id))
            .GroupBy(transfer => (transfer.Day, entries[transfer.Id].AssetId, entries[transfer.Id].Quantity, From: PortuCsv.CounterpartyOrDefault(transfer.Note ?? ""), To: transfer.Portfolio))
            .ToDictionary(static group => group.Key, static group => new Queue<Guid>(group.Select(static transfer => transfer.Id)));
        var paired = 0;

        foreach (var transferOut in transfers.Where(transfer => transfer.Kind == TransactionKind.TransferOut && entries.ContainsKey(transfer.Id)))
        {
            var key = (transferOut.Day, entries[transferOut.Id].AssetId, -entries[transferOut.Id].Quantity, From: (string?)transferOut.Portfolio, To: PortuCsv.CounterpartyOrDefault(transferOut.Note ?? "") ?? "");

            if (!ins.TryGetValue(key, out var candidates) || !candidates.TryDequeue(out var transferInId))
                continue;

            paired++;

            await dbContext.Transactions
                .Where(transaction => transaction.Id == transferInId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.TransferOutTransactionId, transferOut.Id), token);
        }

        return new TransferPairing(paired, transfers.Count - (2 * paired));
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
            .Select(static group => new { group.Key.Portfolio, group.Key.AssetId, group.Key.Symbol, group.Key.Day, Quantity = group.Sum(static entry => entry.Quantity) })
            .ToListAsync(token);

        var warnings = new List<string>();

        foreach (var holding in changes.GroupBy(static change => (change.Portfolio, change.Symbol, change.AssetId)).OrderBy(static holding => holding.Key))
        {
            var balance = 0m;

            foreach (var change in holding.OrderBy(static change => change.Day))
            {
                balance += change.Quantity;

                if (balance < 0)
                {
                    warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{holding.Key.Portfolio}: {holding.Key.Symbol} je {change.Day:yyyy-MM-dd} v mínusu"));

                    break;
                }
            }
        }

        return warnings;
    }

    private readonly record struct AssetKey(AssetKind Kind, string Symbol);

    private sealed record ResolvedPortfolios(Dictionary<string, Guid> Ids, List<string> Created);

    private sealed record ResolvedAssets(Dictionary<AssetKey, Asset> Assets, List<string> Created);

    /// <summary>
    /// The pairs made and the transfers of every Portu account left without a pair.
    /// </summary>
    private sealed record TransferPairing(int Paired, int Unpaired);
}
