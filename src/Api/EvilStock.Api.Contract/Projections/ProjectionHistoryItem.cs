namespace EvilBrains.EvilStock.Api.Contract.Projections;

/// <summary>
/// The selection at the end of a day of its history, in CZK.
/// </summary>
public sealed record ProjectionHistoryItem
{
    public required DateOnly Day { get; init; }

    public required decimal Value { get; init; }

    public required decimal Invested { get; init; }
}
