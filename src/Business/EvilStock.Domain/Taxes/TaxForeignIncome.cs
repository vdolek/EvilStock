namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The foreign dividends and interest of a year in CZK as attachment 4 of the return takes them: the gross income, the
/// separate base in whole hundreds, its tax, the income whose tax withheld abroad is credited, that tax up to the treaty
/// rate, the credit and what remains to pay in whole korunas; `Withheld` is all the tax withheld abroad.
/// </summary>
public sealed record TaxForeignIncome(
    decimal Gross,
    decimal Withheld,
    decimal Credit,
    decimal Tax,
    decimal ToPay,
    List<TaxCountry> Countries,
    decimal SeparateBase,
    decimal CreditIncome,
    decimal PaidAbroad);
