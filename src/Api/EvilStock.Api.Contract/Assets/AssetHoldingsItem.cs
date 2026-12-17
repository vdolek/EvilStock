namespace EvilBrains.EvilStock.Api.Contract.Assets;

/// <summary>
/// The assets of a selection over a range, in CZK.
/// </summary>
public sealed record AssetHoldingsItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    /// <summary>
    /// By value from the highest, those without one last.
    /// </summary>
    public required IReadOnlyList<AssetHoldingItem> Assets { get; init; }
}
