namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Pieces of an asset an account acquired on one day, with what they cost; the cost is unknown for pieces that came
/// from outside the records without a price.
/// </summary>
public sealed record TaxLot(Guid AccountId, Guid AssetId, DateOnly Acquired, decimal Quantity, TaxAmount? Cost)
{
    /// <summary>
    /// Whether the pieces are employee shares granted on that day.
    /// </summary>
    public bool Granted { get; init; }
}
