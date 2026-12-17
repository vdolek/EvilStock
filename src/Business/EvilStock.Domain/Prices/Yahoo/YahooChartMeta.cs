namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

/// <summary>
/// <c>GmtOffset</c> is the exchange's offset in seconds when the answer was made; it stands in for an unknown zone.
/// </summary>
public sealed record YahooChartMeta(
    string Currency,
    long? GmtOffset = null,
    string? ExchangeTimezoneName = null,
    string? InstrumentType = null,
    string? LongName = null,
    string? ShortName = null,
    string? FullExchangeName = null);
