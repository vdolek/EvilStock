namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// A return since the day before a period, at the end of a day.
/// </summary>
public sealed record DayReturn(DateOnly Day, double Return);
