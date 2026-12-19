namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The foreign dividends and interest of a year in CZK in the order of attachment 4 of the return: the gross income,
/// the separate base in whole hundreds, its tax, the income whose tax withheld abroad is credited, that tax up to the
/// treaty rate, the credit and what remains to pay in whole korunas; then all the tax withheld abroad and the countries.
/// </summary>
public sealed record TaxForeignIncome(
    decimal Gross,
    decimal SeparateBase,
    decimal Tax,
    decimal CreditIncome,
    decimal PaidAbroad,
    decimal Credit,
    decimal ToPay,
    decimal Withheld,
    List<TaxCountry> Countries);
