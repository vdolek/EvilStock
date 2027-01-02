using EvilBrains.EvilStock.Api.Contract.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// The selection over the period against the chosen benchmarks, amounts in CZK, returns as fractions.
/// </summary>
public sealed record BenchmarkComparisonItem
{
    public required InvestmentPeriodItem Period { get; init; }

    /// <summary>
    /// The day of the selection's first transaction; none without one.
    /// </summary>
    public DateOnly? FirstDay { get; init; }

    /// <summary>
    /// The value of the selection at the end of the period.
    /// </summary>
    public required decimal Value { get; init; }

    public required IReadOnlyList<BenchmarkSelectionDayItem> Days { get; init; }

    /// <summary>
    /// The time-weighted return of the selection in each calendar year of the period.
    /// </summary>
    public required IReadOnlyList<BenchmarkYearItem> Years { get; init; }

    /// <summary>
    /// The chosen benchmarks in the order asked.
    /// </summary>
    public required IReadOnlyList<BenchmarkItem> Benchmarks { get; init; }

    /// <summary>
    /// The symbols of what the selection held on a day of the period without a price.
    /// </summary>
    public required IReadOnlyList<string> AssetsWithoutPrice { get; init; }
}
