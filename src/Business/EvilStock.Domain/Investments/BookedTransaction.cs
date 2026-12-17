namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A transaction as the ledger booked it: the value of the day of its entries in CZK, the cost that came or went with
/// them, whether it is dust, the portfolio on the other side of a paired transfer, whether every entry of a transfer
/// had a price, and each entry as booked.
/// </summary>
internal readonly record struct BookedTransaction(
    HistoryTransaction Transaction,
    decimal Market,
    decimal CostMoved,
    bool Dust,
    Guid? OtherPortfolioId,
    bool Priced,
    IReadOnlyList<BookedEntry> Entries);
