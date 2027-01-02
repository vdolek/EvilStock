namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The most a source country may withhold from a portfolio dividend of a Czech individual under its treaty with
/// Czechia; SDD-013 holds the source of each rate. Only rates read in the text of the treaty belong here.
/// </summary>
public static class TreatyRates
{
    private static readonly Dictionary<string, decimal> Rates = new(StringComparer.Ordinal)
    {
        ["AT"] = 10m / 100,
        ["AU"] = 15m / 100,
        ["BE"] = 15m / 100,
        ["BG"] = 10m / 100,
        ["BR"] = 15m / 100,
        ["CA"] = 15m / 100,
        ["CH"] = 15m / 100,
        ["CN"] = 10m / 100,
        ["CY"] = 5m / 100,
        ["DE"] = 15m / 100,
        ["DK"] = 15m / 100,
        ["EE"] = 15m / 100,
        ["ES"] = 15m / 100,
        ["FI"] = 15m / 100,
        ["FR"] = 10m / 100,
        ["GB"] = 15m / 100,
        ["GR"] = 15m / 100,
        ["HK"] = 5m / 100,
        ["HR"] = 5m / 100,
        ["HU"] = 15m / 100,
        ["IE"] = 15m / 100,
        ["IL"] = 15m / 100,
        ["IN"] = 10m / 100,
        ["IS"] = 15m / 100,
        ["IT"] = 15m / 100,
        ["JP"] = 15m / 100,
        ["KR"] = 5m / 100,
        ["LI"] = 15m / 100,
        ["LT"] = 15m / 100,
        ["LU"] = 10m / 100,
        ["LV"] = 15m / 100,
        ["MX"] = 10m / 100,
        ["NL"] = 10m / 100,
        ["NO"] = 15m / 100,
        ["NZ"] = 15m / 100,
        ["PL"] = 5m / 100,
        ["PT"] = 15m / 100,
        ["RO"] = 10m / 100,
        ["SE"] = 10m / 100,
        ["SG"] = 5m / 100,
        ["SI"] = 15m / 100,
        ["SK"] = 15m / 100,
        ["TW"] = 10m / 100,
        ["US"] = 15m / 100,
        ["ZA"] = 15m / 100,
    };

    /// <summary>
    /// The rate as a fraction; none for a country whose treaty has not been verified.
    /// </summary>
    public static decimal? Of(string country)
    {
        return Rates.TryGetValue(country, out var rate) ? rate : null;
    }
}
