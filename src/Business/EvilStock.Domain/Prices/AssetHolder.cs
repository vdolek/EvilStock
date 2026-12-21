namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// A user with an entry of an asset.
/// </summary>
public sealed record AssetHolder(Guid AssetId, Guid UserId);
