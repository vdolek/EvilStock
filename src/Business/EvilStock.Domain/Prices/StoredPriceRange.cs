namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The first and the last day of an asset's stored prices.
/// </summary>
public sealed record StoredPriceRange(Guid AssetId, DateOnly First, DateOnly Last);
