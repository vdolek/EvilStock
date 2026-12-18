namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The foreign dividends and interest of one source country in CZK, the tax withheld there and the part of it credited;
/// the country is empty where the source is unknown.
/// </summary>
public sealed record TaxCountry(string Country, decimal Gross, decimal Withheld, decimal Credit);
