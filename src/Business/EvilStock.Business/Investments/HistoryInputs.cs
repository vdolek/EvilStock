using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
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

        var assets = await dbContext.Assets
            .Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId, asset.Symbol, asset.Isin, asset.Name, asset.ShownSymbol))
            .ToListAsync(token);

        var prices = await dbContext.Prices
            .Where(price => price.Day <= lastDay)
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);

        // The ledger pairs a transfer before it cuts at the last day, so a pair's later side comes along.
        var rows = await dbContext.Transactions
            .Where(transaction => transaction.Day <= lastDay
                || (transaction.TransferOutTransaction != null && transaction.TransferOutTransaction.Day <= lastDay)
                || dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id && other.Day <= lastDay))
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
                pair.entry == null ? null : new HistoryEntry(pair.entry.AssetId, pair.entry.Quantity)))
            .ToListAsync(token);

        var transactions = rows
            .GroupBy(static row => row.TransactionId)
            .Select(Transaction)
            .ToList();

        span?.SetTag("prices", prices.Count);
        span?.SetTag("transactions", transactions.Count);

        return new HistoryInputs(assets, prices, transactions);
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
            first.GrossAssetId);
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
        HistoryEntry? Entry);
}
