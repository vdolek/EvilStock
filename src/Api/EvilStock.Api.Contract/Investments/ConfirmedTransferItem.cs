using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A transfer the user confirmed as a deposit or a withdrawal, or paired as an exchange; it can be taken back.
/// </summary>
public sealed record ConfirmedTransferItem
{
    public required Guid TransactionId { get; init; }

    public required DateOnly Day { get; init; }

    public required string Portfolio { get; init; }

    public required string Account { get; init; }

    public required Platform Platform { get; init; }

    /// <summary>
    /// <see cref="TransactionKind.TransferOut"/> or <see cref="TransactionKind.TransferIn"/>.
    /// </summary>
    public required TransactionKind Kind { get; init; }

    public required string Symbol { get; init; }

    /// <summary>
    /// The quantity of the asset moved.
    /// </summary>
    public required decimal Quantity { get; init; }

    /// <summary>
    /// The value of the day in CZK; none without a price or for an exchange.
    /// </summary>
    public decimal? Value { get; init; }

    /// <summary>
    /// The transaction in a blockchain explorer, where the source knows it.
    /// </summary>
    public string? ExplorerUrl { get; init; }

    /// <summary>
    /// For an exchange, the coin on its other side; none for a deposit or a withdrawal.
    /// </summary>
    public string? ExchangedFor { get; init; }
}
