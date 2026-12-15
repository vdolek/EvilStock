namespace EvilBrains.EvilStock.Api.Contract.Transfers;

/// <summary>
/// A transfer the application paired with its other side by itself, or an arrival paired with an AnyCoin purchase;
/// by its transfer in.
/// </summary>
public sealed record PairedTransferItem
{
    public required Guid TransactionId { get; init; }

    public required DateOnly Day { get; init; }

    /// <summary>
    /// The portfolio the transfer out left; for an AnyCoin purchase, the portfolio of the arrival.
    /// </summary>
    public required TransferSideItem From { get; init; }

    public required TransferSideItem To { get; init; }

    public required string Symbol { get; init; }

    /// <summary>
    /// The quantity received.
    /// </summary>
    public required decimal Quantity { get; init; }

    /// <summary>
    /// The value of the day in CZK of what was received; none without a price.
    /// </summary>
    public decimal? Value { get; init; }

    /// <summary>
    /// Either side in a blockchain explorer, where its source knows it.
    /// </summary>
    public string? ExplorerUrl { get; init; }

    /// <summary>
    /// The CZK paid for an AnyCoin purchase; none for a transfer.
    /// </summary>
    public decimal? Paid { get; init; }
}
