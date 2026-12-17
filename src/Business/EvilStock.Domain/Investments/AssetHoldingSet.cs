namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The assets of a selection over a range of days, by value from the highest, those without one last.
/// </summary>
public sealed record AssetHoldingSet(DateOnly From, DateOnly To, IReadOnlyList<AssetHolding> Assets);
