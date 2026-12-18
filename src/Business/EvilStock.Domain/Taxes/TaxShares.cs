namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The employee share grants of a year in CZK; the tax sums the grants that have a rate.
/// </summary>
public sealed record TaxShares(decimal Income, decimal Tax, List<TaxShareGrant> Grants);
