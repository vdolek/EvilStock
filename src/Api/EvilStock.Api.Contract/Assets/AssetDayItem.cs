namespace EvilBrains.EvilStock.Api.Contract.Assets;

/// <summary>
/// The asset at the end of a day; a price and what needs it are missing before the asset has one.
/// </summary>
public sealed record AssetDayItem
{
    public required DateOnly Day { get; init; }

    /// <summary>
    /// Of one piece.
    /// </summary>
    public decimal? Price { get; init; }

    public required decimal Quantity { get; init; }

    /// <summary>
    /// The cost of one piece; none without pieces.
    /// </summary>
    public decimal? AverageCost { get; init; }

    public decimal? Value { get; init; }

    /// <summary>
    /// Since the day before the range.
    /// </summary>
    public decimal? Profit { get; init; }
}
