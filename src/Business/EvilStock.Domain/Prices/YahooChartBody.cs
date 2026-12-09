namespace EvilBrains.EvilStock.Domain.Prices;

public sealed record YahooChartBody(IReadOnlyList<YahooChartResult> Result);
