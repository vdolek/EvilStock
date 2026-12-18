namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

public static class YahooSymbols
{
    /// <summary>
    /// The symbols to try for an asset without a price symbol, in order: the offers of the search by ISIN, then the
    /// symbol derived from a Trading 212 ticker, or the asset's own symbol where it is none.
    /// </summary>
    public static List<string> Candidates(string symbol, IReadOnlyList<string> isinOffers)
    {
        return isinOffers.Append(FromTrading212(symbol) ?? symbol).Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// <c>XXX_US_EQ</c> is a US listing, <c>XXXl_EQ</c> London and <c>XXXd_EQ</c> Xetra.
    /// </summary>
    private static string? FromTrading212(string ticker)
    {
        if (ticker.EndsWith("_US_EQ", StringComparison.Ordinal) && ticker.Length > 6)
            return ticker[..^6];

        if (!ticker.EndsWith("_EQ", StringComparison.Ordinal) || ticker.Length < 5)
            return null;

        var root = ticker[..^4];

        return ticker[^4] switch
        {
            'l' => root + ".L",
            'd' => root + ".DE",
            _ => null,
        };
    }
}
