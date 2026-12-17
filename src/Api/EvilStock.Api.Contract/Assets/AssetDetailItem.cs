namespace EvilBrains.EvilStock.Api.Contract.Assets;

/// <summary>
/// One asset of a selection over a range, in CZK.
/// </summary>
public sealed record AssetDetailItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    public required AssetHoldingItem Holding { get; init; }

    /// <summary>
    /// Every day of the range.
    /// </summary>
    public required IReadOnlyList<AssetDayItem> Days { get; init; }

    /// <summary>
    /// The buys and sales of the range, by day.
    /// </summary>
    public required IReadOnlyList<AssetTradeItem> Trades { get; init; }

    /// <summary>
    /// The value of the whole selection at the last day.
    /// </summary>
    public required decimal SelectionValue { get; init; }
}
