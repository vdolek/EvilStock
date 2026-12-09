namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

public sealed record YahooSearchResponse(IReadOnlyList<YahooSearchQuote> Quotes);
