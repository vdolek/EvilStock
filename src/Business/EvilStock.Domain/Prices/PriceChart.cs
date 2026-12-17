namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The closes of a symbol in its <c>Currency</c>, unadjusted for the <c>Splits</c> of the range; <c>Name</c> is the
/// asset's name where the source gives one.
/// </summary>
public sealed record PriceChart(string Currency, IReadOnlyList<DayClose> Closes, IReadOnlyList<StockSplit> Splits, string? Name = null);
