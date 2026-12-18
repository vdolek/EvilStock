namespace EvilBrains.EvilStock.Api.Contract.Benchmarks;

/// <summary>
/// The selection at the end of a day: its value, the value at the start of the period plus the flows since, and its
/// time-weighted return since the start of the period.
/// </summary>
public sealed record BenchmarkSelectionDayItem
{
    public required DateOnly Day { get; init; }

    public required decimal Value { get; init; }

    public required decimal Deposited { get; init; }

    public required double TimeWeightedReturn { get; init; }
}
