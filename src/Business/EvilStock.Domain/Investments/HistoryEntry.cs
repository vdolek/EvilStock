namespace EvilBrains.EvilStock.Domain.Investments;

public sealed record HistoryEntry(Guid AssetId, decimal Quantity);
