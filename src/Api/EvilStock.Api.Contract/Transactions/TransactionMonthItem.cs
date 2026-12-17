namespace EvilBrains.EvilStock.Api.Contract.Transactions;

/// <summary>
/// A month of the filtered transactions, its totals in CZK and positive.
/// </summary>
public sealed record TransactionMonthItem
{
    /// <summary>
    /// The first day of the month.
    /// </summary>
    public required DateOnly Month { get; init; }

    public required int Count { get; init; }

    public required decimal Bought { get; init; }

    public required decimal Sold { get; init; }

    public required decimal Deposits { get; init; }

    public required decimal Withdrawals { get; init; }
}
