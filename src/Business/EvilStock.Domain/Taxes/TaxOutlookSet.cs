namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// What the rest of the year allows: the income left to the limit of each kind where the year has one, the lots that
/// pass the time test within the coming months and the employee shares after tax.
/// </summary>
public sealed record TaxOutlookSet(decimal? SecuritiesLeft, decimal? CryptoLeft, List<TaxOutlookLot> Lots, List<TaxOutlookShares> Shares);
