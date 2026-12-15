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
        var assets = await dbContext.Assets
            .Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId, asset.Symbol))
            .ToListAsync(token);

        var prices = await dbContext.Prices
            .Where(price => price.Day <= lastDay)
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);

        // The ledger pairs a transfer before it cuts at the last day, so a pair's later side comes along.
        var transactions = await dbContext.Transactions
            .Where(transaction => transaction.Day <= lastDay
                || (transaction.TransferOutTransaction != null && transaction.TransferOutTransaction.Day <= lastDay)
                || dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id && other.Day <= lastDay))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new HistoryTransaction(
                transaction.Id,
                transaction.PortfolioId,
                transaction.Day,
                transaction.Kind,
                transaction.TransferOutTransactionId,
                transaction.Confirmed,
                transaction.Entries
                    .Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity))
                    .ToList()))
            .ToListAsync(token);

        return new HistoryInputs(assets, prices, transactions);
    }
}
