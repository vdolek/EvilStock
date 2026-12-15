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
    /// The portfolio on the other side, where the row names it.
    /// </summary>
    public string? Counterparty { get; init; }

    /// <summary>
    /// For a coin transfer out, the transfers in of other coins it may be paired with as an exchange, by day.
    /// </summary>
    public required IReadOnlyList<ExchangeCandidateItem> ExchangeCandidates { get; init; }
}
