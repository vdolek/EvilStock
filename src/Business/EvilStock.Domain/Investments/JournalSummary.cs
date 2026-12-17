namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The totals of rows of the transaction list, in CZK and positive: what buys paid and sales received with the profit
/// they realized, deposits, withdrawals, income, and fees and taxes.
/// </summary>
public sealed record JournalSummary(
    int Count,
    decimal Bought,
    int Buys,
    decimal Sold,
    int Sales,
    decimal Realized,
    decimal Deposits,
    decimal Withdrawals,
    decimal Income,
    decimal Fees);
