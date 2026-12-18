namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Pieces of an asset that left an account, with the lots they took, oldest first. <c>Income</c> is what the pieces
/// brought before the fee: the cash of a sale with its fee, or the value of the day of what an exchange received; an
/// outflow has none, and a sale or an exchange has none without a price. <c>Fee</c> is the fee of a sale.
/// </summary>
public sealed record TaxDisposal(
    Guid TransactionId,
    Guid PortfolioId,
    Guid AccountId,
    DateOnly Day,
    TaxDisposalKind Kind,
    Guid AssetId,
    decimal Quantity,
    TaxAmount? Income,
    TaxAmount? Fee,
    IReadOnlyList<TaxLot> Lots);
