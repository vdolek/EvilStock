namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The company event a <see cref="TransactionKind.StockSplit"/> belongs to, with its totals over the account's
/// portfolios. The new asset takes the share <c>CostShare</c> of the cost of the old one: all of it in a merger, which
/// also takes <c>FromQuantity</c> pieces of the old one away.
/// </summary>
public sealed record CorporateAction(
    Guid EventId,
    CorporateEventKind Kind,
    Guid FromAssetId,
    Guid ToAssetId,
    decimal FromQuantity,
    decimal ToQuantity,
    decimal CostShare,
    bool KeepsAcquisitionDay);
