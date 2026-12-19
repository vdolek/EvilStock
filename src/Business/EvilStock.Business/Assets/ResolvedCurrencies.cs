using EvilBrains.EvilStock.Data.Entities;

namespace EvilBrains.EvilStock.Business.Assets;

/// <summary>
/// The currency asset of each symbol and those of them just created.
/// </summary>
internal sealed record ResolvedCurrencies(Dictionary<string, Asset> Assets, IReadOnlyList<Asset> Created);
