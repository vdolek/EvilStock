namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An asset over the selection at the end of a day, in CZK: the price of a piece, the pieces, the cost of a piece,
/// their value, and the profit since the day before the range. A price and what needs it are missing before the asset
/// has one.
/// </summary>
public sealed record AssetDay(DateOnly Day, decimal? Price, decimal Quantity, decimal? AverageCost, decimal? Value, decimal? Profit);
