namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A lot a sale took, its cost in CZK (none where unknown), the days it was held and whether it passed the holding
/// test.
/// </summary>
public sealed record TaxSaleLot(DateOnly Acquired, decimal Quantity, decimal? Cost, int HeldDays, bool Exempt)
{
    /// <summary>
    /// The allocation year whose rate kind the user has not chosen and converts the cost by; none otherwise.
    /// </summary>
    public int? UnchosenGrantYear { get; init; }
}
