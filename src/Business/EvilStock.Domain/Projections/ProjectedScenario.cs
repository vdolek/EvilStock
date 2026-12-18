namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// A percentile of the projected value and its profit over the invested amount.
/// </summary>
public sealed record ProjectedScenario(double Value, double Profit);
