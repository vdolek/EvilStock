namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The projection at the end of a step: its deposit, the invested amount, the 10th, 50th and 90th percentile of the
/// paths, and the share of paths below the invested amount.
/// </summary>
public sealed record ProjectedMonth(
    DateOnly Day,
    double Deposit,
    double Invested,
    ProjectedScenario Pessimistic,
    ProjectedScenario Realistic,
    ProjectedScenario Optimistic,
    double LossProbability);
