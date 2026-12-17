namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// An entry as the ledger booked it, in CZK: the value of the day, the cost it added or took away, and the profit it
/// realized.
/// </summary>
internal readonly record struct BookedEntry(int Asset, decimal Quantity, decimal Market, decimal Cost, decimal Realized);
