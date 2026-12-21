using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// What a price download fetches.
/// </summary>
public static class PriceTargets
{
    // A late correction of a source lands in the days already stored.
    private const int OverlapDays = 7;

    // A fund, its currency, the koruna.
    private const int MaxQuoteDepth = 3;

    /// <summary>
    /// Every asset with an entry and every quote asset of one, each from its last stored day, or from its first entry
    /// where nothing is stored that far back, less the overlap. A currency rate starts on 1 January of that entry's year.
    /// </summary>
    public static List<PriceTarget> List(IReadOnlyList<AssetFirstDay> firstDays, IReadOnlyList<StoredPriceRange> stored, IReadOnlyList<PricedAsset> assets)
    {
        var assetsById = assets.ToDictionary(static asset => asset.Id);
        var storedById = stored.ToDictionary(static range => range.AssetId);
        var needed = new Dictionary<Guid, DateOnly>();

        foreach (var first in firstDays)
        {
            Guid? assetId = first.AssetId;

            for (var depth = 0; depth < MaxQuoteDepth && assetId is { } current; depth++, assetId = assetsById[current].QuoteAssetId)
                needed[current] = needed.TryGetValue(current, out var day) && day < first.Day ? day : first.Day;
        }

        return needed
            .Where(pair => assetsById[pair.Key].PriceSource != PriceSource.None)
            .Select(pair =>
            {
                var asset = assetsById[pair.Key];

                // The uniform tax rate of a year averages the rates of all its months.
                var neededDay = asset.PriceSource == PriceSource.Cnb ? new DateOnly(pair.Value.Year, 1, 1) : pair.Value;

                // History missing before the first stored day is downloaded whole.
                var from = storedById.TryGetValue(pair.Key, out var range) && range.First <= neededDay ? range.Last : neededDay;

                return new PriceTarget(asset.Id, asset.PriceSource, asset.PriceSymbol, asset.Symbol, asset.Isin, asset.QuoteSymbol, from.AddDays(-OverlapDays));
            })
            .OrderBy(static target => target.PriceSymbol ?? target.Symbol, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// The users who need each asset priced: the holders of an asset and of every asset quoted in it.
    /// </summary>
    public static Dictionary<Guid, HashSet<Guid>> Holders(IReadOnlyList<AssetHolder> holders, IReadOnlyList<PricedAsset> assets)
    {
        var assetsById = assets.ToDictionary(static asset => asset.Id);
        var needed = new Dictionary<Guid, HashSet<Guid>>();

        foreach (var holder in holders)
        {
            Guid? assetId = holder.AssetId;

            for (var depth = 0; depth < MaxQuoteDepth && assetId is { } current; depth++, assetId = assetsById[current].QuoteAssetId)
            {
                if (needed.TryGetValue(current, out var users))
                    users.Add(holder.UserId);
                else
                    needed[current] = [holder.UserId];
            }
        }

        return needed;
    }
}
