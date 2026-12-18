namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A lot a sale took: the day it was acquired, the quantity, its cost in CZK where known, the days it was held and
/// whether it passed the holding test.
/// </summary>
public sealed record TaxSaleLotItem
{
    public required DateOnly Acquired { get; init; }

    public required decimal Quantity { get; init; }

    public decimal? Cost { get; init; }

    public required int HeldDays { get; init; }

    public required bool Exempt { get; init; }
}
