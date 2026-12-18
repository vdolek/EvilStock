namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// The return of a benchmark since the day before the period and the value of the shadow portfolio at the end of a
/// day, in CZK.
/// </summary>
public sealed record BenchmarkDay(DateOnly Day, double Return, decimal ShadowValue);
