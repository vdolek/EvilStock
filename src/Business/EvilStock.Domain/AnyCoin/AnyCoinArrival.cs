namespace EvilBrains.EvilStock.Domain.AnyCoin;

/// <summary>
/// An unpaired transfer in to the wallet.
/// </summary>
public sealed record AnyCoinArrival(Guid TransactionId, string Coin, DateOnly Day, decimal Quantity);
