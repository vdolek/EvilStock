namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What joins the same asset from different sources: a stock or a fund by its ISIN, anything else by its kind and
/// symbol.
/// </summary>
public static class AssetKey
{
    public static string Of(HistoryAsset asset)
    {
        if (asset.Kind is AssetKind.Stock or AssetKind.Fund && asset.Isin is { Length: > 0 } isin)
            return "isin-" + isin;

        return $"{asset.Kind.ToString().ToLowerInvariant()}-{asset.Symbol}";
    }
}
