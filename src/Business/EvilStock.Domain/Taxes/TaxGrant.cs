namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Employee shares granted, at their value of the day; none without a price.
/// </summary>
public sealed record TaxGrant(Guid TransactionId, Guid AccountId, Guid AssetId, DateOnly Day, decimal Quantity, TaxAmount? Value);
