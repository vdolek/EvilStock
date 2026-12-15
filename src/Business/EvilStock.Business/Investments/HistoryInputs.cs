using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// What the history is calculated from up to a last day.
/// </summary>
internal sealed record HistoryInputs(IReadOnlyList<HistoryAsset> Assets, IReadOnlyList<HistoryPrice> Prices, IReadOnlyList<HistoryTransaction> Transactions)
{
    public static async Task<HistoryInputs> Load(ApplicationDbContext dbContext, IDbContextFactory<ApplicationDbContext> contexts, DateOnly lastDay, CancellationToken token)
    {
        var assets = await dbContext.Assets
            .Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId, asset.Symbol))
            .ToListAsync(token);

        // The prices load on a connection of their own while the transactions load on the scoped one.
        var prices = ListPrices(contexts, lastDay, token);
        var transactions = ListTransactions(dbContext, lastDay, token);
        await Task.WhenAll(prices, transactions);

        return new HistoryInputs(assets, await prices, await transactions);
    }

    private static async Task<List<HistoryPrice>> ListPrices(IDbContextFactory<ApplicationDbContext> contexts, DateOnly lastDay, CancellationToken token)
    {
        await using var dbContext = await contexts.CreateDbContextAsync(token);

        return await dbContext.Prices
            .Where(price => price.Day <= lastDay)
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);
    }

    private static async Task<List<HistoryTransaction>> ListTransactions(ApplicationDbContext dbContext, DateOnly lastDay, CancellationToken token)
    {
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
                pair.entry == null ? null : new HistoryEntry(pair.entry.AssetId, pair.entry.Quantity)))
            .ToListAsync(token);

        return
        [
            .. rows
                .GroupBy(static row => row.TransactionId)
                .Select(Transaction),
        ];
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
            [.. rows.Select(static row => row.Entry).OfType<HistoryEntry>()]);
    }

    /// <summary>
    /// A transaction with one of its entries, or with none when it has no entry.
    /// </summary>
    private sealed record TransactionRow(Guid TransactionId, Guid PortfolioId, DateOnly Day, TransactionKind Kind, Guid? TransferOutTransactionId, bool Confirmed, HistoryEntry? Entry);
}
