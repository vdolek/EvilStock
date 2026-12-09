namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The closes of a symbol in its <c>Currency</c>; <c>SplitDay</c> is the last split of the range, before which the
/// closes are adjusted for it.
/// </summary>
public sealed record PriceChart(string Currency, IReadOnlyList<DayClose> Closes, DateOnly? SplitDay);
