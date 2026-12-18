namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The crypto-assets that reference one official currency (e-money tokens); the exemptions of crypto-assets do not
/// apply to them.
/// </summary>
public static class EmoneyTokens
{
    private static readonly HashSet<string> Symbols = new(
        ["USDC", "USDT", "EURC", "EURT", "EURCV", "EURI", "EURQ", "USDQ", "PYUSD", "FDUSD", "TUSD", "BUSD", "USDP", "GUSD", "DAI", "USDS", "RLUSD", "USD1"],
        StringComparer.OrdinalIgnoreCase);

    public static bool Contains(string symbol)
    {
        return Symbols.Contains(symbol);
    }

    /// <summary>
    /// A symbol that names a currency and is not on the list.
    /// </summary>
    public static bool LooksLikeOne(string symbol)
    {
        return !Contains(symbol)
            && (symbol.Contains("USD", StringComparison.OrdinalIgnoreCase) || symbol.Contains("EUR", StringComparison.OrdinalIgnoreCase));
    }
}
