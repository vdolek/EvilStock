namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The closes of a symbol in its <c>Currency</c>, unadjusted for the <c>Splits</c> of the range; <c>Name</c> is the
/// asset's name, <c>Exchange</c> the exchange it is quoted on and <c>InstrumentType</c> Yahoo's kind of it, where the
/// source gives them.
/// </summary>
public sealed record PriceChart(
    string Currency,
    IReadOnlyList<DayClose> Closes,
    IReadOnlyList<StockSplit> Splits,
    string? Name = null,
    string? Exchange = null,
    string? InstrumentType = null);
