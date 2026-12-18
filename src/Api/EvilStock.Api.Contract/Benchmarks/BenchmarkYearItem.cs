namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// A return of a calendar year from <c>From</c> to <c>To</c>; the period cuts the first and the last year.
/// </summary>
public sealed record BenchmarkYearItem
{
    public required int Year { get; init; }

    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required double Return { get; init; }
}
