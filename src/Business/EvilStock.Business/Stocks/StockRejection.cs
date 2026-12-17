namespace EvilBrains.EvilStock.Business.Stocks;

/// <summary>
/// The symbol is no stock, or one quoted in a currency the evidence does not keep; the reason says which.
/// </summary>
public sealed record StockRejection(string Reason);
