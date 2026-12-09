namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The day of an asset's first entry.
/// </summary>
public sealed record AssetFirstDay(Guid AssetId, DateOnly Day);
