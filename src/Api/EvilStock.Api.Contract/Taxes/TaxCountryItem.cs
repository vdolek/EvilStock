namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The foreign dividends and interest of one source country in CZK; the country is empty where the source is unknown.
/// </summary>
public sealed record TaxCountryItem
{
    public required string Country { get; init; }

    public required decimal Gross { get; init; }

    public required decimal Withheld { get; init; }

    public required decimal Credit { get; init; }
}
