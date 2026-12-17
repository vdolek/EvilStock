namespace EvilBrains.EvilStock.Api.Contract.Projections;

/// <summary>
/// A scenario's value and its profit over the invested amount, in CZK.
/// </summary>
public sealed record ProjectionScenarioItem
{
    public required double Value { get; init; }

    public required double Profit { get; init; }
}
