namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

public sealed record YahooChartBody(IReadOnlyList<YahooChartResult> Result);
