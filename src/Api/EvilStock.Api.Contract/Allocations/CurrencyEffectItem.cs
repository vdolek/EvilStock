namespace EvilBrains.EvilStock.Api.Contract.Allocations;

/// <summary>
/// The profit of the selection over the range split by currency part, in CZK: its price, its income and fees, and the
/// move of the ČNB rate, which <c>FxDays</c> sums up to each of the days.
/// </summary>
public sealed record CurrencyEffectItem
{
    public required decimal Profit { get; init; }

    public required decimal Price { get; init; }

    public required decimal Income { get; init; }

    public required decimal Fx { get; init; }

    public required IReadOnlyList<decimal> FxDays { get; init; }

    /// <summary>
    /// Every part in the order of the allocation's parts, then any other with a profit over the range.
    /// </summary>
    public required IReadOnlyList<CurrencyEffectPartItem> Parts { get; init; }
}
