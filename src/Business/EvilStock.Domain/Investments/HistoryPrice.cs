namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The close of a day, in the asset's quote asset.
/// </summary>
public sealed record HistoryPrice(Guid AssetId, DateOnly Day, decimal Close);
