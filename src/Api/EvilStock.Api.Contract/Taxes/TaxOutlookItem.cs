namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The outlook of the current year in CZK: the income left to the limit of each kind where the year has one, the lots
/// that pass the time test within three months and the employee shares accounts after tax.
/// </summary>
public sealed record TaxOutlookItem
{
    public decimal? SecuritiesLeft { get; init; }

    public decimal? CryptoLeft { get; init; }

    public required IReadOnlyList<TaxOutlookLotItem> Lots { get; init; }

    public required IReadOnlyList<TaxOutlookSharesItem> Shares { get; init; }
}
