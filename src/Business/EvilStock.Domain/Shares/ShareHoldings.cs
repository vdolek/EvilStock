using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Domain.Shares;

public static class ShareHoldings
{
    // Far finer than any broker's fraction of a share.
    private const int Decimals = 6;

    /// <summary>
    /// What each split adds to the shares held before its day; none where nothing is held then.
    /// </summary>
    public static List<ShareChange> SplitChanges(IReadOnlyList<ShareChange> entries, IEnumerable<StockSplit> splits)
    {
        var changes = new List<ShareChange>();

        foreach (var split in splits.OrderBy(static split => split.Day))
        {
            var held = entries.Concat(changes).Where(change => change.Day < split.Day).Sum(static change => change.Quantity);

            if (held <= 0)
                continue;

            var change = Math.Round(held * split.Ratio, Decimals, MidpointRounding.AwayFromZero) - held;

            if (change != 0)
                changes.Add(new ShareChange(split.Day, change));
        }

        return changes;
    }

    /// <summary>
    /// The changes of the splits that can be booked: all of them, unless they would leave fewer than no shares; then
    /// the splits that would are left out.
    /// </summary>
    public static BookableSplits Bookable(IReadOnlyList<ShareChange> entries, IReadOnlyList<StockSplit> splits)
    {
        var all = SplitChanges(entries, splits);

        if (FirstShortfall([.. entries, .. all]) is null)
            return new BookableSplits(all, []);

        var kept = new List<StockSplit>();
        var leftOut = new List<DateOnly>();

        foreach (var split in splits.OrderBy(static split => split.Day))
        {
            if (NewShortfall([.. entries, .. SplitChanges(entries, kept)], [.. entries, .. SplitChanges(entries, [.. kept, split])]) is null)
                kept.Add(split);
            else
                leftOut.Add(split.Day);
        }

        return new BookableSplits(SplitChanges(entries, kept), leftOut);
    }

    /// <summary>
    /// The first day at whose end fewer than no shares are held and fewer than before the change, or
    /// <see langword="null"/> when there is none.
    /// </summary>
    public static ShareShortfall? NewShortfall(IReadOnlyList<ShareChange> before, IReadOnlyList<ShareChange> after)
    {
        foreach (var day in before.Concat(after).Select(static change => change.Day).Distinct().Order())
        {
            var held = after.Where(change => change.Day <= day).Sum(static change => change.Quantity);

            if (held < 0 && held < before.Where(change => change.Day <= day).Sum(static change => change.Quantity))
                return new ShareShortfall(day, held);
        }

        return null;
    }

    /// <summary>
    /// The first day at whose end fewer than no shares are held, or <see langword="null"/> when there is none.
    /// </summary>
    public static ShareShortfall? FirstShortfall(IEnumerable<ShareChange> changes)
    {
        var held = 0m;

        foreach (var day in changes.GroupBy(static change => change.Day).OrderBy(static day => day.Key))
        {
            held += day.Sum(static change => change.Quantity);

            if (held < 0)
                return new ShareShortfall(day.Key, held);
        }

        return null;
    }
}
