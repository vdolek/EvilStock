namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// An employee shares account after tax in CZK: granted in the year with the marginal rate as a fraction and the tax,
/// held today with its value, the tax of a sale today and the value left; incomplete where a held lot has no price or
/// no cost.
/// </summary>
public sealed record TaxOutlookSharesItem
{
    public required Guid AccountId { get; init; }

    public required string AccountName { get; init; }

    public required string Symbol { get; init; }

    public required decimal Granted { get; init; }

    public required decimal GrantedQuantity { get; init; }

    public decimal? GrantRate { get; init; }

    public required decimal GrantTax { get; init; }

    public required decimal Held { get; init; }

    public required decimal Value { get; init; }

    public required decimal SaleTax { get; init; }

    public required decimal Net { get; init; }

    public required bool Incomplete { get; init; }
}
