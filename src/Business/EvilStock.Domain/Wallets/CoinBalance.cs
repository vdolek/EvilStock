namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// What an address holds of a coin on the blockchain.
/// </summary>
public sealed record CoinBalance(string Coin, decimal Quantity);
