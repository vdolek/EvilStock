using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// An open lot that passes the time test soon: its first exempt day, its value today, its cost and its gain in CZK; no
/// cost or gain where the cost is unknown, no value or gain without a price.
/// </summary>
public sealed record TaxOutlookLotItem
{
    public required TaxCategory Category { get; init; }

    public required string AssetKey { get; init; }

    public required string Symbol { get; init; }

    public string? Name { get; init; }

    public required Guid AccountId { get; init; }

    public required string AccountName { get; init; }

    public required Platform Platform { get; init; }

    public required DateOnly Acquired { get; init; }

    public required DateOnly ExemptFrom { get; init; }

    public required decimal Quantity { get; init; }

    public decimal? Value { get; init; }

    public decimal? Cost { get; init; }

    public decimal? Gain { get; init; }
}
