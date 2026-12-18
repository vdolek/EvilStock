using EvilBrains.EvilStock.Domain.Benchmarks;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A day of a benchmark's source: the EUR close of its fund, the monthly change of the consumer price index in % dated
/// the month's last day, or the repo rate in % from the day it took effect.
/// </summary>
[PrimaryKey(nameof(Benchmark), nameof(Day))]
public sealed record BenchmarkValue
{
    public Benchmark Benchmark { get; init; }

    public DateOnly Day { get; init; }

    public decimal Value { get; init; }
}
