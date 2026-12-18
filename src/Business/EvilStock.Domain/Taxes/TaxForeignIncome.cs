namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The foreign dividends and interest of a year in CZK: the gross base, the tax withheld abroad, the credit, the tax of
/// the base and what remains to pay.
/// </summary>
public sealed record TaxForeignIncome(decimal Gross, decimal Withheld, decimal Credit, decimal Tax, decimal ToPay, List<TaxCountry> Countries);
