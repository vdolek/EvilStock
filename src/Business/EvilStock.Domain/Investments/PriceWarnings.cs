namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What is suspicious about the stored prices of held assets. Nothing is withheld; the prices stay in use.
/// </summary>
public static class PriceWarnings
{
    // Weekends and holidays leave no week without a price.
    public const int StaleDays = 7;

    // Doubling or halving is a jump; a rounding of a 2:1 split with a day's move stays over it.
    public const decimal JumpFactor = 1.8m;

    // Long enough for an owner who opens the app once a week.
    public const int JumpShownDays = 14;

    /// <summary>
    /// The held assets whose newest price is more than <see cref="StaleDays"/> days before <paramref name="day"/>; an
    /// asset without any price is not among them.
    /// </summary>
    public static IReadOnlyList<StalePrice> Stale(IReadOnlyList<Guid> held, IReadOnlyList<HistoryPrice> prices, DateOnly day)
    {
        var ids = held.ToHashSet();

        return prices
            .Where(price => ids.Contains(price.AssetId) && price.Day <= day)
            .GroupBy(static price => price.AssetId)
            .Select(static group => new StalePrice(group.Key, group.Max(static price => price.Day)))
            .Where(stale => day.DayNumber - stale.Day.DayNumber > StaleDays)
            .ToList();
    }

    /// <summary>
    /// For each held asset its latest close of the last <see cref="JumpShownDays"/> days up to <paramref name="day"/>
    /// that is <see cref="JumpFactor"/> times the close before it or that much less. A split of the asset between the
    /// two closes is taken out first.
    /// </summary>
    public static IReadOnlyList<PriceJump> Jumps(
        IReadOnlyList<Guid> held,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<AssetSplit> splits,
        DateOnly day)
    {
        var ids = held.ToHashSet();
        var since = day.AddDays(-JumpShownDays);
        var jumps = new List<PriceJump>();

        foreach (var rows in prices.Where(price => ids.Contains(price.AssetId) && price.Day <= day).GroupBy(static price => price.AssetId))
        {
            var closes = rows.OrderBy(static price => price.Day).ToList();

            for (var index = closes.Count - 1; index > 0 && closes[index].Day > since; index--)
            {
                var (before, after) = (closes[index - 1], closes[index]);
                var ratio = splits
                    .Where(split => split.AssetId == rows.Key && split.Day > before.Day && split.Day <= after.Day)
                    .Aggregate(1m, static (product, split) => product * split.Ratio);
                var change = after.Close * ratio / before.Close;
                var factor = change < 1 ? 1 / change : change;

                if (factor < JumpFactor)
                    continue;

                jumps.Add(new PriceJump(rows.Key, after.Day, factor));

                break;
            }
        }

        return jumps;
    }
}
