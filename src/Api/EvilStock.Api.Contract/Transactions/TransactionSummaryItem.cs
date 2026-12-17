namespace EvilBrains.EvilStock.Api.Contract.Transactions;

/// <summary>
/// Totals in CZK, each positive.
/// </summary>
public sealed record TransactionSummaryItem
{
    public required decimal Bought { get; init; }

    public required int Buys { get; init; }

    public required decimal Sold { get; init; }

    public required int Sales { get; init; }

    /// <summary>
    /// What sales and what else left the records realized.
    /// </summary>
    public required decimal Realized { get; init; }

    public required decimal Deposits { get; init; }

    public required decimal Withdrawals { get; init; }

    /// <summary>
    /// Dividends, returns of capital, interest and rewards.
    /// </summary>
    public required decimal Income { get; init; }

    /// <summary>
    /// Fees and taxes.
    /// </summary>
    public required decimal Fees { get; init; }
}
