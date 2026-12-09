using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A split of the asset as its price source reports it: from <c>Day</c> on, one piece is <c>Ratio</c> pieces.
/// </summary>
[PrimaryKey(nameof(AssetId), nameof(Day))]
public sealed record Split
{
    public Guid AssetId { get; init; }

    public Asset? Asset { get; init; }

    public DateOnly Day { get; init; }

    public decimal Ratio { get; init; }
}
