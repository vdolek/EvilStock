using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices;

public static class CryptoPrices
{
    // Binance lacks these coins over part of the time they were held.
    private static readonly Dictionary<string, string> YahooSymbols = new(StringComparer.Ordinal)
    {
        ["MATIC"] = "POL28321-USD",
        ["MKR"] = "MKR-USD",
        ["ONDO"] = "ONDO-USD",
        ["TON"] = "GRAM-USD",
        ["WAXL"] = "AXL17799-USD",
    };

    /// <summary>
    /// Where the price of a coin comes from, in US dollars: Binance against USDT, or Yahoo for the listed exceptions.
    /// </summary>
    public static CryptoPriceSymbol Symbol(string coin)
    {
        return YahooSymbols.TryGetValue(coin, out var yahoo)
            ? new CryptoPriceSymbol(PriceSource.Yahoo, yahoo)
            : new CryptoPriceSymbol(PriceSource.Binance, coin + "USDT");
    }
}
