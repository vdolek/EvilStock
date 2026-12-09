namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

/// <summary>
/// <c>Timestamp</c> and the closes of the first quote run in parallel; a range without trading has neither.
/// </summary>
public sealed record YahooChartResult(YahooChartMeta Meta, YahooIndicators Indicators, IReadOnlyList<long>? Timestamp = null, YahooEvents? Events = null);
