using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Shares;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Shares;

/// <summary>
/// The split transactions of an employee shares portfolio, as its entries and the stored splits of its stock make them.
/// </summary>
internal static class ShareSplits
{
    /// <summary>
    /// Replaces the portfolio's split transactions where they differ, leaving out a split that would leave fewer than no
    /// shares, and answers what it newly booked and left out. The caller holds the share entry lock in a transaction and acts as the
    /// portfolio's user.
    /// </summary>
    public static async Task<SplitBooking> Book(ApplicationDbContext dbContext, Guid portfolioId, Guid assetId, DateTime created, CancellationToken token)
    {
        var booked = await dbContext.Entries
            .Where(entry => entry.Transaction!.PortfolioId == portfolioId && entry.Transaction.Kind == TransactionKind.StockSplit)
            .OrderBy(static entry => entry.Transaction!.Day)
            .Select(static entry => new ShareChange(entry.Transaction!.Day, entry.Quantity))
            .ToListAsync(token);

        var splits = await ListSplits(dbContext, assetId, token);
        var bookable = ShareHoldings.Bookable(await ListEntries(dbContext, portfolioId, token), splits);
        var added = splits
            .Where(split => bookable.Changes.Any(change => change.Day == split.Day) && !booked.Exists(change => change.Day == split.Day))
            .OrderBy(static split => split.Day)
            .ToList();
        var booking = new SplitBooking(added, bookable.LeftOut);

        if (bookable.Changes.SequenceEqual(booked))
            return booking;

        await dbContext.Transactions
            .Where(transaction => transaction.PortfolioId == portfolioId && transaction.Kind == TransactionKind.StockSplit)
            .ExecuteDeleteAsync(token);

        var transactions = bookable.Changes
            .Select(change => new Transaction
            {
                // Sorts before the entries of its day.
                Id = Guid.CreateVersion7(new DateTimeOffset(change.Day, TimeOnly.MinValue, TimeSpan.Zero)),
                PortfolioId = portfolioId,
                Day = change.Day,
                Kind = TransactionKind.StockSplit,
                DedupeKey = string.Create(CultureInfo.InvariantCulture, $"split:{change.Day:yyyy-MM-dd}"),
                Entries = [new Entry { AssetId = assetId, Quantity = change.Quantity }],
            })
            .ToList();

        dbContext.Transactions.AddRange(transactions);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        // The database stamps Created on insert.
        var ids = transactions.ConvertAll(static transaction => transaction.Id);

        await dbContext.Transactions
            .Where(transaction => ids.Contains(transaction.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.Created, created), token);

        return booking;
    }

    /// <summary>
    /// The portfolio's changes of shares with every stored split, booked or not.
    /// </summary>
    public static async Task<List<ShareChange>> ListChanges(ApplicationDbContext dbContext, Guid portfolioId, Guid assetId, CancellationToken token)
    {
        var entries = await ListEntries(dbContext, portfolioId, token);

        return [.. entries, .. ShareHoldings.SplitChanges(entries, await ListSplits(dbContext, assetId, token))];
    }

    private static async Task<List<ShareChange>> ListEntries(ApplicationDbContext dbContext, Guid portfolioId, CancellationToken token)
    {
        return await dbContext.Entries
            .Where(entry => entry.Transaction!.PortfolioId == portfolioId && entry.Transaction.Kind != TransactionKind.StockSplit && entry.Asset!.Kind == AssetKind.Stock)
            .Select(static entry => new ShareChange(entry.Transaction!.Day, entry.Quantity))
            .ToListAsync(token);
    }

    private static async Task<List<StockSplit>> ListSplits(ApplicationDbContext dbContext, Guid assetId, CancellationToken token)
    {
        return await dbContext.Splits
            .Where(split => split.AssetId == assetId)
            .Select(static split => new StockSplit(split.Day, split.Ratio))
            .ToListAsync(token);
    }
}
