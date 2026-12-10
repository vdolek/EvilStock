using EvilBrains.EvilStock.Domain.AnyCoin;

namespace EvilBrains.EvilStock.Business.AnyCoin;

internal static class AnyCoinWarnings
{
    /// <summary>
    /// A warning for each arrival more than one purchase fits.
    /// </summary>
    public static List<string> Ambiguous(IReadOnlyList<AnyCoinArrival> arrivals)
    {
        return
        [
            .. arrivals
                .OrderBy(static arrival => arrival.Day)
                .ThenBy(static arrival => arrival.Coin, StringComparer.Ordinal)
                .Select(static arrival => string.Create(CultureInfo.InvariantCulture, $"{arrival.Coin}: příchod {arrival.Day:yyyy-MM-dd} sedí na víc nákupů z AnyCoinu")),
        ];
    }
}
