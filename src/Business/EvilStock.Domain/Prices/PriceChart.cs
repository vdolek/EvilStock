namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The closes of a symbol in its <c>Currency</c>; <c>Split</c> tells the range holds a split.
/// </summary>
public sealed record PriceChart(string Currency, IReadOnlyList<DayClose> Closes, bool Split);
