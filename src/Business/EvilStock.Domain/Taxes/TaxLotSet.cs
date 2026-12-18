namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Every disposal in booked order, the lots still open and the warnings.
/// </summary>
public sealed record TaxLotSet(List<TaxDisposal> Disposals, List<TaxLot> Open, List<TaxWarning> Warnings);
