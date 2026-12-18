namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// The return of a benchmark since the start of the period and the value of its shadow portfolio at the end of a day.
/// </summary>
public sealed record BenchmarkDayItem
{
    public required double Return { get; init; }

    public required decimal ShadowValue { get; init; }
}
