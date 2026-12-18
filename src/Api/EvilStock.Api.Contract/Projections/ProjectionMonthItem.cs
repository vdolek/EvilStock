namespace EvilBrains.EvilStock.Api.Contract.Projections;

/// <summary>
/// The projection at the end of a step, in CZK: the step's deposit, the invested amount, the 10th, 50th and 90th
/// percentile of the paths, and the share of paths below the invested amount as a fraction.
/// </summary>
public sealed record ProjectionMonthItem
{
    public required DateOnly Day { get; init; }

    public required double Deposit { get; init; }

    public required double Invested { get; init; }

    public required ProjectionScenarioItem Pessimistic { get; init; }

    public required ProjectionScenarioItem Realistic { get; init; }

    public required ProjectionScenarioItem Optimistic { get; init; }

    public required double LossProbability { get; init; }
}
