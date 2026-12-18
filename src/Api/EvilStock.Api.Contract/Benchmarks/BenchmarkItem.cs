using EvilBrains.EvilStock.Domain.Benchmarks;

namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// A benchmark with the first and the last day its source has a value for; the comparison is missing where the
/// benchmark has no level on the day before the period.
/// </summary>
public sealed record BenchmarkItem
{
    public required Benchmark Benchmark { get; init; }

    public DateOnly? FirstDay { get; init; }

    public DateOnly? LastDay { get; init; }

    public BenchmarkResultItem? Result { get; init; }
}
