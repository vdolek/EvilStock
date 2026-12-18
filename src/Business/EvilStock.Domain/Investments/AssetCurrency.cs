namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The currency part an asset belongs to: cash its own currency, another asset the currency it is quoted in, every coin
/// the one part <see cref="Crypto"/>.
/// </summary>
public static class AssetCurrency
{
    public const string Crypto = "Crypto";

    public const string Koruna = "CZK";

    // A fund, its currency, the koruna; a longer chain is a cycle.
    private const int MaxDepth = 3;

    /// <summary>
    /// The symbol of the asset's currency, <see cref="Crypto"/> for a coin; none for an asset quoted in no currency.
    /// </summary>
    public static string? Key(HistoryAsset asset, IReadOnlyDictionary<Guid, HistoryAsset> assets)
    {
        if (asset.Kind == AssetKind.Crypto)
            return Crypto;

        var current = asset;

        for (var depth = 0; depth < MaxDepth; depth++)
        {
            if (current.Kind == AssetKind.Currency)
                return current.Symbol;

            if (current.QuoteAssetId is not { } quoteAssetId || !assets.TryGetValue(quoteAssetId, out var quote))
                return null;

            current = quote;
        }

        return null;
    }
}
