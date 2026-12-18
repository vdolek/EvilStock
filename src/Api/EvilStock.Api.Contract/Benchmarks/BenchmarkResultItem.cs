namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// A benchmark over the period: its return and the shadow portfolio. A difference is the selection's figure minus the
/// benchmark's. An annual figure exists only for a period longer than a year, a money-weighted one only where a rate
/// solves the flows.
/// </summary>
public sealed record BenchmarkResultItem
{
    public required double Return { get; init; }

    public required double? ReturnAnnual { get; init; }

    public required double ReturnDifference { get; init; }

    public required double? ReturnDifferenceAnnual { get; init; }

    public required decimal ShadowValue { get; init; }

    public required double? MoneyWeightedReturn { get; init; }

    public required double? MoneyWeightedReturnAnnual { get; init; }

    public required decimal ValueDifference { get; init; }

    /// <summary>
    /// One a day of the selection, in the same order.
    /// </summary>
    public required IReadOnlyList<BenchmarkDayItem> Days { get; init; }

    /// <summary>
    /// One a year of the selection, in the same order.
    /// </summary>
    public required IReadOnlyList<BenchmarkYearReturnItem> Years { get; init; }
}
