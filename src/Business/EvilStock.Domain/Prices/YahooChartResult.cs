namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// <c>Timestamp</c> and the closes of the first quote run in parallel; a range without trading has neither.
/// </summary>
public sealed record YahooChartResult(YahooChartMeta Meta, IReadOnlyList<long>? Timestamp, YahooIndicators Indicators, YahooEvents? Events);
