namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A part of the value of a selection: its value at the end of the range and, for the first parts, day by day.
/// <c>Asset</c> names a part made of assets by one of them, the first with a name.
/// </summary>
public sealed record AllocationPart(string Key, HistoryAsset? Asset, decimal Value, IReadOnlyList<decimal>? Values);
