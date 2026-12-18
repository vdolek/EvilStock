namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// The return of a calendar year from <c>From</c> to <c>To</c>, the first and the last year cut by the period.
/// </summary>
public sealed record YearReturn(int Year, DateOnly From, DateOnly To, double Return);
