namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Every disposal in booked order, the lots still open, the employee share grants, the crypto rewards, the warnings
/// and the value of one piece of each open asset in CZK on the last day; an asset without a price has none.
/// </summary>
public sealed record TaxLotSet(
    List<TaxDisposal> Disposals,
    List<TaxLot> Open,
    List<TaxGrant> Grants,
    List<TaxReward> Rewards,
    List<TaxWarning> Warnings,
    Dictionary<Guid, decimal> Prices);
