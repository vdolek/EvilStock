namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

public sealed record YahooSearchQuote(string Symbol, string? QuoteType = null, string? LongName = null, string? ShortName = null, string? ExchDisp = null);
