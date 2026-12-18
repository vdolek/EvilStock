namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// An open lot that passes the time test soon: the first exempt day, its value today and its gain in CZK; no cost or
/// gain where the cost is unknown, no value or gain without a price.
/// </summary>
public sealed record TaxOutlookLot(
    Guid AccountId,
    Guid AssetId,
    TaxCategory Category,
    DateOnly Acquired,
    DateOnly ExemptFrom,
    decimal Quantity,
    decimal? Value,
    decimal? Cost,
    decimal? Gain);
