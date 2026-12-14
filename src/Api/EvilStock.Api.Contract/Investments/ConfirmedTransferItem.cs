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

    /// <summary>
    /// <see cref="TransactionKind.TransferOut"/> or <see cref="TransactionKind.TransferIn"/>.
    /// </summary>
    public required TransactionKind Kind { get; init; }

    public required string Symbol { get; init; }

    /// <summary>
    /// For an exchange, the coin on its other side; none for a deposit or a withdrawal.
    /// </summary>
    public string? ExchangedFor { get; init; }
}
