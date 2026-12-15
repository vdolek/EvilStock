namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A transaction as the ledger booked it: the value of the day of its entries in CZK, the cost that came or went with
/// them, whether it is dust, the portfolio on the other side of a paired transfer, and whether every entry of a transfer
/// without its other side had a price.
/// </summary>
internal readonly record struct BookedTransaction(HistoryTransaction Transaction, decimal Market, decimal CostMoved, bool Dust, Guid? OtherPortfolioId, bool Priced);
