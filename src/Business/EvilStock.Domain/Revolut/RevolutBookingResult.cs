namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// The transactions of the rows, and the rows that bring none, kept as they came.
/// </summary>
public sealed record RevolutBookingResult(IReadOnlyList<RevolutTransaction> Transactions, IReadOnlyList<RevolutRow> Unbooked);
