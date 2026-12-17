using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices.Yahoo;

namespace EvilBrains.EvilStock.Domain.Stocks;

public static class StockOffers
{
    public const int MaxCount = 8;

    private const string Equity = "EQUITY";

    /// <summary>
    /// The stocks of a Yahoo search in its order, at most <see cref="MaxCount"/>: only equities with a valid symbol,
    /// each symbol once; the name is the long one, or the short one, or the symbol.
    /// </summary>
    public static List<StockOffer> Read(YahooSearchResponse response)
    {
        var offers = response.Quotes
            .Where(static quote => string.Equals(quote.QuoteType, Equity, StringComparison.Ordinal))
            .Select(Offer)
            .OfType<StockOffer>()
            .DistinctBy(static offer => offer.Symbol, StringComparer.Ordinal)
            .Take(MaxCount);

        return [.. offers];
    }

    /// <summary>
    /// Whether Yahoo's kind of an instrument is a stock.
    /// </summary>
    public static bool IsStock(string? instrumentType)
    {
        return string.Equals(instrumentType, Equity, StringComparison.Ordinal);
    }

    private static StockOffer? Offer(YahooSearchQuote quote)
    {
        if (StockSymbol.ParseOrDefault(quote.Symbol) is not { } symbol)
            return null;

        var name = AssetNames.ParseOrDefault(quote.LongName) ?? AssetNames.ParseOrDefault(quote.ShortName) ?? symbol;

        return new StockOffer(symbol, name, AssetNames.ParseOrDefault(quote.ExchDisp));
    }
}
