using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A transfer whose other side has not been brought yet.
/// </summary>
public sealed record UnpairedTransferItem
{
    public required DateOnly Day { get; init; }

    public required string Portfolio { get; init; }

    /// <summary>
    /// <see cref="TransactionKind.TransferOut"/> or <see cref="TransactionKind.TransferIn"/>.
    /// </summary>
    public required TransactionKind Kind { get; init; }

    public required string Symbol { get; init; }

    /// <summary>
    /// The portfolio on the other side, where the row names it.
    /// </summary>
    public string? Counterparty { get; init; }
}
