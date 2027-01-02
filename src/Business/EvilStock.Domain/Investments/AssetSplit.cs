namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// From <see cref="Day"/> on, one piece of the asset is <see cref="Ratio"/> pieces.
/// </summary>
public sealed record AssetSplit(Guid AssetId, DateOnly Day, decimal Ratio);
