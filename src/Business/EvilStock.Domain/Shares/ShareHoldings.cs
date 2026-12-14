namespace EvilBrains.EvilStock.Domain.Shares;

public static class ShareHoldings
{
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
