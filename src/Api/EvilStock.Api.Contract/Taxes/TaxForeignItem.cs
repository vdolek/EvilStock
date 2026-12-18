namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The foreign dividends and interest of the year in CZK: the gross base, the tax withheld abroad, the credit, the tax
/// of the base, what remains to pay, and the source countries.
/// </summary>
public sealed record TaxForeignItem
{
    public required decimal Gross { get; init; }

    public required decimal Withheld { get; init; }

    public required decimal Credit { get; init; }

    public required decimal Tax { get; init; }

    public required decimal ToPay { get; init; }

    public required IReadOnlyList<TaxCountryItem> Countries { get; init; }
}
