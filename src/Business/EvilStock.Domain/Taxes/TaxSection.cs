namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The sales of securities or of crypto-assets in a year in CZK: the income counted against the limit, the limit where
/// the year has one, whether the limit exempted them, the exempt and taxable income, the expenses of the taxable part,
/// the part of them claimed up to the taxable income, the loss left unclaimed (§ 10 odst. 4 ZDP), the base and the tax.
/// </summary>
public sealed record TaxSection(
    TaxCategory Category,
    decimal Income,
    decimal LimitIncome,
    decimal? Limit,
    bool WithinLimit,
    decimal Exempt,
    decimal TaxableIncome,
    decimal Expenses,
    decimal ClaimableExpenses,
    decimal UnclaimedLoss,
    decimal Base,
    decimal Tax,
    List<TaxSale> Sales);
