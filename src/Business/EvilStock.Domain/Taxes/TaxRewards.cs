namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The crypto rewards of a year in CZK by kind, the income taxable and its tax.
/// </summary>
public sealed record TaxRewards(List<TaxRewardRow> Rows, decimal TaxableIncome, decimal Tax);
