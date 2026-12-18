namespace EvilBrains.EvilStock.Domain.Prices.Csu;

/// <summary>
/// The position of each category code along its dimension.
/// </summary>
public sealed record CsuCategory(IReadOnlyDictionary<string, int> Index);
