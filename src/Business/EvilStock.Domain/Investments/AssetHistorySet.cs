namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// One asset of a selection over a range: its holding, its days, its trades by day, and the value of the whole
/// selection at the end in CZK. No holding where the selection neither held nor moved the asset within the range.
/// </summary>
public sealed record AssetHistorySet(AssetHolding? Holding, IReadOnlyList<AssetDay> Days, IReadOnlyList<AssetTrade> Trades, decimal SelectionValue);
