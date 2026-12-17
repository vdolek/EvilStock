namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// A step of a projection ending on <c>Day</c>; <c>Fraction</c> is its share of the days of its month.
/// </summary>
public sealed record ProjectionStep(DateOnly Day, double Fraction);
