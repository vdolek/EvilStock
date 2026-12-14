namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// The fee an address paid for a confirmed transaction it sent, in the network's coin.
/// </summary>
public sealed record EvmFee(string TransactionId, DateOnly Day, string Coin, decimal Quantity);
