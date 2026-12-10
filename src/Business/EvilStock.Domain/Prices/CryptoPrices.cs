namespace EvilBrains.EvilStock.Domain.Prices;

public static class CryptoPrices
{
    // Yahoo lists several coins under a suffixed symbol; the bare one is another token or missing.
    private static readonly Dictionary<string, string> YahooSymbols = new(StringComparer.Ordinal)
    {
        ["AAVE"] = "AAVE-USD",
        ["ADA"] = "ADA-USD",
        ["APT"] = "APT21794-USD",
        ["ARB"] = "ARB11841-USD",
        ["AVAX"] = "AVAX-USD",
        ["BNB"] = "BNB-USD",
        ["BTC"] = "BTC-USD",
        ["COAI"] = "COAI38489-USD",
        ["DOGE"] = "DOGE-USD",
        ["DOT"] = "DOT-USD",
        ["ETH"] = "ETH-USD",
        ["FLOW"] = "FLOW-USD",
        ["GRAM"] = "GRAM-USD",
        ["HBAR"] = "HBAR-USD",
        ["LINK"] = "LINK-USD",
        ["MATIC"] = "POL28321-USD",
        ["MKR"] = "MKR-USD",
        ["ONDO"] = "ONDO-USD",
        ["OP"] = "OP-USD",
        ["PEPE"] = "PEPE24478-USD",
        ["POL"] = "POL28321-USD",
        ["SOL"] = "SOL-USD",
        ["SUI"] = "SUI20947-USD",
        ["TIA"] = "TIA-USD",
        ["TRX"] = "TRX-USD",
        ["VET"] = "VET-USD",
        ["WAXL"] = "AXL17799-USD",
        ["WEPE"] = "WEPE-USD",
        ["XRP"] = "XRP-USD",
    };

    /// <summary>
    /// The Yahoo symbol of a coin's price in US dollars; <see langword="null"/> for a coin not listed, which has no price
    /// source.
    /// </summary>
    public static string? YahooSymbolOrDefault(string coin)
    {
        return YahooSymbols.GetValueOrDefault(coin);
    }
}
