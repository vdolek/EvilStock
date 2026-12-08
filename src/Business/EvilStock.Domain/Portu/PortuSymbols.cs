namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// Portu names a fund by its Bloomberg ticker: the symbol and the exchange.
/// </summary>
public static class PortuSymbols
{
    /// <summary>
    /// The Yahoo symbol, or <see langword="null"/> where Yahoo does not carry the fund or the exchange is unknown.
    /// </summary>
    public static string? YahooSymbolOrDefault(string symbol)
    {
        // Yahoo lists this fund under its German ticker only.
        if (string.Equals(symbol, "SX5EEX GY", StringComparison.Ordinal))
            return "EXW1.DE";

        var parts = symbol.Split(' ');

        if (parts.Length != 2)
            return null;

        return parts[1] switch
        {
            "GY" => parts[0] + ".DE",
            "LN" => parts[0] + ".L",
            "US" => parts[0],
            _ => null,
        };
    }
}
