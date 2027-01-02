namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// Shares the totals of a spin-off or a merger among the portfolios holding the old asset, by the pieces each holds.
/// </summary>
public static class CorporateDistribution
{
    private const int Decimals = 10;

    /// <summary>
    /// The part of <paramref name="total"/> of each holding, in their order; the largest takes the rounding.
    /// </summary>
    public static IReadOnlyList<decimal> Split(decimal total, IReadOnlyList<decimal> held)
    {
        var sum = held.Sum();
        var parts = held.Select(pieces => Math.Round(total * pieces / sum, Decimals, MidpointRounding.ToZero)).ToArray();

        parts[Enumerable.Range(0, held.Count).MaxBy(index => held[index])] += total - parts.Sum();

        return parts;
    }
}
