namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The employee share grants of the year in CZK; the tax sums the grants of accounts with the year's taxation set.
/// </summary>
public sealed record TaxSharesItem
{
    public required decimal Income { get; init; }

    public required decimal Tax { get; init; }

    public required IReadOnlyList<TaxShareGrantItem> Grants { get; init; }
}
