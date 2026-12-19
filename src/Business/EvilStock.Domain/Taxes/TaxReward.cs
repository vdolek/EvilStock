namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A crypto reward credited, at its value of the day; none without a price.
/// </summary>
public sealed record TaxReward(Guid TransactionId, Guid PortfolioId, DateOnly Day, TaxRewardKind Kind, TaxAmount? Value);
