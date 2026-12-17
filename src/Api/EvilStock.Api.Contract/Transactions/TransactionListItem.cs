namespace EvilBrains.EvilStock.Api.Contract.Transactions;

/// <summary>
/// One page of the transactions of a selection over a range, the newest first, in CZK.
/// </summary>
public sealed record TransactionListItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    /// <summary>
    /// Of the transactions the asset and the search leave.
    /// </summary>
    public required TransactionSummaryItem Summary { get; init; }

    /// <summary>
    /// How many transactions of each group the asset and the search leave, in the order of the groups.
    /// </summary>
    public required IReadOnlyList<TransactionGroupItem> Groups { get; init; }

    /// <summary>
    /// Every month of the filtered transactions, the newest first.
    /// </summary>
    public required IReadOnlyList<TransactionMonthItem> Months { get; init; }

    /// <summary>
    /// How many transactions the filters leave.
    /// </summary>
    public required int Total { get; init; }

    public required IReadOnlyList<TransactionItem> Items { get; init; }

    /// <summary>
    /// Every asset of the selection's transactions in the range, by name.
    /// </summary>
    public required IReadOnlyList<TransactionAssetItem> Assets { get; init; }
}
