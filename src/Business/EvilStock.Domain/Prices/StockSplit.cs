namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// From <c>Day</c> on, one piece is <c>Ratio</c> pieces.
/// </summary>
public sealed record StockSplit(DateOnly Day, decimal Ratio);
