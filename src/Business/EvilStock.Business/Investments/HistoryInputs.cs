using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// What the history is calculated from up to a last day.
/// </summary>
internal sealed record HistoryInputs(IReadOnlyList<HistoryAsset> Assets, IReadOnlyList<HistoryPrice> Prices, IReadOnlyList<HistoryTransaction> Transactions)
{
    public static async Task<HistoryInputs> Load(ApplicationDbContext dbContext, DateOnly lastDay, CancellationToken token)
    {
        using var span = Spans.Source.StartActivity("Load history inputs");

        var assets = await ListAssets(dbContext, token);
        var prices = await ListPrices(dbContext.Prices.Where(price => price.Day <= lastDay), token);

        // The ledger pairs a transfer before it cuts at the last day, so a pair's later side comes along.
        var transactions = await ListTransactions(
            dbContext.Transactions.Where(transaction => transaction.Day <= lastDay
                || (transaction.TransferOutTransaction != null && transaction.TransferOutTransaction.Day <= lastDay)
                || dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id && other.Day <= lastDay)),
            token);

        span?.SetTag("prices", prices.Count);
        span?.SetTag("transactions", transactions.Count);

        return new HistoryInputs(assets, prices, transactions);
    }

    /// <summary>
    /// The shown symbols of the assets, each once, in order.
    /// </summary>
    public IReadOnlyList<string> Symbols(IReadOnlyList<Guid> assetIds)
    {
        var symbols = this.Assets.ToDictionary(static asset => asset.Id, static asset => asset.ShownSymbol);

        return assetIds.Select(assetId => symbols[assetId]).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    }

    /// <summary>
    /// Only what pairs the transfers and values them on their day: the transfers, the prices of what they move and the
    /// trades that price it where the source does not. What a portfolio holds does not follow from these.
    /// </summary>
    public static async Task<HistoryInputs> LoadTransfers(ApplicationDbContext dbContext, CancellationToken token)
    {
        using var span = Spans.Source.StartActivity("Load transfer inputs");

        var assets = await ListAssets(dbContext, token);

        var movedAssetIds = await dbContext.Entries
            .Where(static entry => entry.Transaction!.Kind == TransactionKind.TransferOut || entry.Transaction.Kind == TransactionKind.TransferIn)
            .Select(static entry => entry.AssetId)
            .Distinct()
            .ToListAsync(token);
        var pricedAssetIds = WithQuotes(movedAssetIds, assets);

        var prices = await ListPrices(dbContext.Prices.Where(price => pricedAssetIds.Contains(price.AssetId)), token);

        var transactions = await ListTransactions(
            dbContext.Transactions.Where(transaction => transaction.Kind == TransactionKind.TransferOut
                || transaction.Kind == TransactionKind.TransferIn
                || ((transaction.Kind == TransactionKind.Buy || transaction.Kind == TransactionKind.Sell)
                    && transaction.Entries.Any(entry => movedAssetIds.Contains(entry.AssetId) && entry.Asset!.Kind != AssetKind.Currency))),
            token);

        span?.SetTag("prices", prices.Count);
        span?.SetTag("transactions", transactions.Count);

        return new HistoryInputs(assets, prices, transactions);
    }

    /// <summary>
    /// The assets with those they are quoted in, up to the koruna.
    /// </summary>
    private static HashSet<Guid> WithQuotes(List<Guid> assetIds, List<HistoryAsset> assets)
    {
        var quotes = assets.ToDictionary(static asset => asset.Id, static asset => asset.QuoteAssetId);
        var withQuotes = new HashSet<Guid>();

        foreach (var assetId in assetIds)
        {
            Guid? next = assetId;

            while (next is { } current && withQuotes.Add(current))
                next = quotes[current];
        }

        return withQuotes;
    }

    private static async Task<List<HistoryAsset>> ListAssets(ApplicationDbContext dbContext, CancellationToken token)
    {
        return await dbContext.Assets
            .Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId, asset.Symbol, asset.Isin, asset.Name, asset.ShownSymbol))
            .ToListAsync(token);
    }

    private static async Task<List<HistoryPrice>> ListPrices(IQueryable<Price> prices, CancellationToken token)
    {
        return await prices
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);
    }

    private static async Task<List<HistoryTransaction>> ListTransactions(IQueryable<Transaction> transactions, CancellationToken token)
    {
        var rows = await transactions
            .SelectMany(static transaction => transaction.Entries.DefaultIfEmpty(), static (transaction, entry) => new { transaction, entry })
            .OrderBy(static pair => pair.transaction.Day)
            .ThenBy(static pair => pair.transaction.Id)
            .ThenBy(static pair => pair.entry!.Id)
            .Select(static pair => new TransactionRow(
                pair.transaction.Id,
                pair.transaction.PortfolioId,
                pair.transaction.Day,
                pair.transaction.Kind,
                pair.transaction.TransferOutTransactionId,
                pair.transaction.Confirmed,
                pair.transaction.SubjectAssetId,
                pair.transaction.Fee,
                pair.transaction.Note,
                pair.transaction.GrossAmount,
                pair.transaction.GrossAssetId,
                pair.entry == null ? null : new HistoryEntry(pair.entry.AssetId, pair.entry.Quantity),
                pair.transaction.CorporateEvent == null
                    ? null
                    : new CorporateAction(
                        pair.transaction.CorporateEvent.Id,
                        pair.transaction.CorporateEvent.Kind,
                        pair.transaction.CorporateEvent.FromAssetId,
                        pair.transaction.CorporateEvent.ToAssetId,
                        pair.transaction.CorporateEvent.FromQuantity,
                        pair.transaction.CorporateEvent.ToQuantity,
                        pair.transaction.CorporateEvent.CostShare,
                        pair.transaction.CorporateEvent.KeepsAcquisitionDay)))
            .ToListAsync(token);

        return rows
            .GroupBy(static row => row.TransactionId)
            .Select(Transaction)
            .ToList();
    }

    /// <summary>
    /// A transaction from its rows, one an entry.
    /// </summary>
    private static HistoryTransaction Transaction(IGrouping<Guid, TransactionRow> rows)
    {
        var first = rows.First();

        return new HistoryTransaction(
            first.TransactionId,
            first.PortfolioId,
            first.Day,
            first.Kind,
            first.TransferOutTransactionId,
            first.Confirmed,
            rows.Select(static row => row.Entry).OfType<HistoryEntry>().ToArray(),
            first.SubjectAssetId,
            first.Fee,
            first.Note,
            first.GrossAmount,
            first.GrossAssetId,
            first.Corporate);
    }

    /// <summary>
    /// A transaction with one of its entries, or with none when it has no entry.
    /// </summary>
    private sealed record TransactionRow(
        Guid TransactionId,
        Guid PortfolioId,
        DateOnly Day,
        TransactionKind Kind,
        Guid? TransferOutTransactionId,
        bool Confirmed,
        Guid? SubjectAssetId,
        decimal? Fee,
        string? Note,
        decimal? GrossAmount,
        Guid? GrossAssetId,
        HistoryEntry? Entry,
        CorporateAction? Corporate);
}
