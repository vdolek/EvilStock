namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// An employee share grant: the income in CZK, and the marginal rate as a fraction and the tax and insurance where the
/// account has the year's taxation set.
/// </summary>
public sealed record TaxShareGrantItem
{
    public required Guid TransactionId { get; init; }

    public required DateOnly Day { get; init; }

    public required Guid AccountId { get; init; }

    public required string AccountName { get; init; }

    public required string Symbol { get; init; }

    public required decimal Quantity { get; init; }

    public required decimal Income { get; init; }

    public decimal? Rate { get; init; }

    public decimal? Tax { get; init; }
}
