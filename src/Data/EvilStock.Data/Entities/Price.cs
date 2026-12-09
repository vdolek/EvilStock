using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// The close of a day in the asset's quote asset; today's row holds the latest price until the close replaces it.
/// </summary>
[PrimaryKey(nameof(AssetId), nameof(Day))]
public sealed record Price
{
    public Guid AssetId { get; init; }

    public Asset? Asset { get; init; }

    public DateOnly Day { get; init; }

    public decimal Close { get; init; }
}
