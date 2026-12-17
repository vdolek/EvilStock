namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What a portfolio holds of an asset at the end of the last booked day, in CZK: the pieces, their cost, the price of a
/// piece, and the profit realized and the income received since the first transaction.
/// </summary>
internal readonly record struct HoldingState(decimal Quantity, decimal Cost, decimal? Price, decimal Realized, decimal Income);
