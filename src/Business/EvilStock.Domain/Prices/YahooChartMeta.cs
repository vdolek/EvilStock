namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// <c>GmtOffset</c> is the exchange's offset in seconds when the answer was made.
/// </summary>
public sealed record YahooChartMeta(string Currency, long GmtOffset, string? ExchangeTimezoneName = null);
