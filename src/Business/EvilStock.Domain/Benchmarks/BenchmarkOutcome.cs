namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// A benchmark over the period of a selection: its return, the value of the shadow portfolio at the end and its
/// money-weighted return. The annual figures exist only for a period longer than a year; the money-weighted ones only
/// where a rate solves the flows.
/// </summary>
public sealed record BenchmarkOutcome(
    IReadOnlyList<BenchmarkDay> Days,
    double Return,
    double? ReturnAnnual,
    decimal ShadowValue,
    double? MoneyWeightedReturn,
    double? MoneyWeightedReturnAnnual);
