using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// A transfer counted as a deposit or a withdrawal for want of its other side, which the user may confirm.
/// </summary>
public sealed record OpenTransferItem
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
    /// The portfolio on the other side, where the row names it.
    /// </summary>
    public string? Counterparty { get; init; }

    /// <summary>
    /// For a coin transfer out, the transfers in of other coins it may be paired with as an exchange, by day.
    /// </summary>
    public required IReadOnlyList<ExchangeCandidateItem> ExchangeCandidates { get; init; }
}
