namespace EvilBrains.EvilStock.Domain.AnyCoin;

/// <summary>
/// A purchase without its arrival, known by the stored row it came in.
/// </summary>
public sealed record AnyCoinPurchase(Guid RawRecordId, string Coin, DateOnly Day, decimal Quantity);
