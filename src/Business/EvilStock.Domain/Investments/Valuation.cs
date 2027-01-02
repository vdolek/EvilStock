namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value of the selection in CZK and the quantities of the assets it holds without a price, by asset.
/// </summary>
internal readonly record struct Valuation(decimal Value, Dictionary<int, decimal> Unpriced);
