namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The name an asset is shown by.
/// </summary>
public static class AssetNames
{
    public const int MaxLength = 200;

    private static readonly Dictionary<string, string> Currencies = new(StringComparer.Ordinal)
    {
        ["AUD"] = "Australský dolar",
        ["CAD"] = "Kanadský dolar",
        ["CHF"] = "Švýcarský frank",
        ["CZK"] = "Česká koruna",
        ["DKK"] = "Dánská koruna",
        ["EUR"] = "Euro",
        ["GBP"] = "Britská libra",
        ["HUF"] = "Maďarský forint",
        ["JPY"] = "Japonský jen",
        ["NOK"] = "Norská koruna",
        ["PLN"] = "Polský zlotý",
        ["SEK"] = "Švédská koruna",
        ["USD"] = "Americký dolar",
    };

    /// <summary>
    /// The trimmed name cut to <see cref="MaxLength"/>, or <see langword="null"/> when nothing remains.
    /// </summary>
    public static string? ParseOrDefault(string? name)
    {
        var trimmed = name?.Trim();

        if (string.IsNullOrEmpty(trimmed))
            return null;

        return trimmed.Length > MaxLength ? trimmed[..MaxLength].TrimEnd() : trimmed;
    }

    /// <summary>
    /// A currency's fixed name; another asset's stored name; the symbol where there is neither.
    /// </summary>
    public static string Display(AssetKind kind, string symbol, string? name)
    {
        if (kind == AssetKind.Currency)
            return Currencies.GetValueOrDefault(symbol, symbol);

        return name ?? symbol;
    }
}
