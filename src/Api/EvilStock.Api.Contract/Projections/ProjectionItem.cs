namespace EvilBrains.EvilStock.Api.Contract.Projections;

public sealed record ProjectionItem
{
    /// <summary>
    /// The end of each month of the history and today.
    /// </summary>
    public required IReadOnlyList<ProjectionHistoryItem> History { get; init; }

    /// <summary>
    /// The end of each month after today and the last day; none without a basis.
    /// </summary>
    public required IReadOnlyList<ProjectionMonthItem> Months { get; init; }

    /// <summary>
    /// None with fewer than two whole months of history.
    /// </summary>
    public required ProjectionBasisItem? Basis { get; init; }

    /// <summary>
    /// The symbols of what the selection holds today without a price.
    /// </summary>
    public required IReadOnlyList<string> AssetsWithoutPrice { get; init; }
}
