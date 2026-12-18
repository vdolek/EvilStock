namespace EvilBrains.EvilStock.Api.Contract.Allocations;

/// <summary>
/// The profit of one currency part over the range, in CZK; the koruna and crypto have no rate and no rate effect.
/// </summary>
public sealed record CurrencyEffectPartItem
{
    /// <summary>
    /// The key of the allocation's part: the symbol of the currency or <c>Crypto</c>.
    /// </summary>
    public required string Key { get; init; }

    /// <summary>
    /// The assets the part holds on the last day.
    /// </summary>
    public required int AssetCount { get; init; }

    /// <summary>
    /// The value of the part's cash on the last day.
    /// </summary>
    public required decimal Cash { get; init; }

    /// <summary>
    /// CZK for one unit of the currency at the end of the day before the range, or on its first day with a rate.
    /// </summary>
    public decimal? RateFrom { get; init; }

    /// <summary>
    /// CZK for one unit of the currency on the last day.
    /// </summary>
    public decimal? RateTo { get; init; }

    public required decimal Profit { get; init; }

    public required decimal Price { get; init; }

    public required decimal Income { get; init; }

    public decimal? Fx { get; init; }

    /// <summary>
    /// The rate effect summed up to each of the days.
    /// </summary>
    public IReadOnlyList<decimal>? FxDays { get; init; }
}
