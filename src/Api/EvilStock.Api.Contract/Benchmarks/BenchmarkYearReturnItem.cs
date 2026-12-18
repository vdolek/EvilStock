namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// The return of a benchmark in a calendar year and the selection's return minus it.
/// </summary>
public sealed record BenchmarkYearReturnItem
{
    public required int Year { get; init; }

    public required double Return { get; init; }

    public required double Difference { get; init; }
}
