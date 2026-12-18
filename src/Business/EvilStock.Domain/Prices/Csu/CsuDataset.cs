namespace EvilBrains.EvilStock.Domain.Prices.Csu;

/// <summary>
/// A JSON-stat 2.0 dataset of the ČSÚ DataStat: the values in the order of the dimensions <c>Id</c>, the last one
/// changing fastest.
/// </summary>
public sealed record CsuDataset(IReadOnlyList<string> Id, IReadOnlyList<int> Size, IReadOnlyDictionary<string, CsuDimension> Dimension, IReadOnlyList<decimal?> Value);
