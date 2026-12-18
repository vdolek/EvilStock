namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A transaction the lots could not follow exactly.
/// </summary>
public sealed record TaxWarning(TaxWarningKind Kind, Guid TransactionId, DateOnly Day, Guid AccountId, Guid AssetId);
