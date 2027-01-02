namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What is suspicious about the stored prices of held assets. Nothing is withheld; the prices stay in use.
/// </summary>
public static class PriceWarnings
{
    // Weekends and holidays leave no week without a price.
    public const int StaleDays = 7;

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
}
