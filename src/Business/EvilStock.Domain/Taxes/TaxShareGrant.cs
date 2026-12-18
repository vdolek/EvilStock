namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Employee shares granted in the year: the income in CZK, and the marginal rate of the account and the tax and
/// insurance where the year has one.
/// </summary>
public sealed record TaxShareGrant(Guid TransactionId, Guid AccountId, Guid AssetId, DateOnly Day, decimal Quantity, decimal Income, decimal? Rate, decimal? Tax);
