namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// A change of an instrument's pieces in a Pie's portfolio, or with no <c>PieId</c> in the portfolio outside Pies.
/// </summary>
public sealed record Trading212Holding(long? PieId, string Ticker, DateOnly Day, decimal Quantity);
