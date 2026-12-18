namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// An employee shares account after tax in CZK: granted in the year with its tax, held today with its value, the tax
/// of a sale today and the value left. Incomplete where a held lot has no price or no cost.
/// </summary>
public sealed record TaxOutlookShares(
    Guid AccountId,
    Guid AssetId,
    decimal Granted,
    decimal GrantedQuantity,
    decimal? GrantRate,
    decimal GrantTax,
    decimal Held,
    decimal Value,
    decimal SaleTax,
    decimal Net,
    bool Incomplete);
