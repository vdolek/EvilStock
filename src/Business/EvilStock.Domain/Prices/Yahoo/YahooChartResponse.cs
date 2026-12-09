namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

/// <summary>
/// The answer of <c>query1.finance.yahoo.com/v8/finance/chart</c>.
/// </summary>
public sealed record YahooChartResponse(YahooChartBody Chart);
