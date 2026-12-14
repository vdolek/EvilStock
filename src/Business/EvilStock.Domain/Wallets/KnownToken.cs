namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// A token the application prices: its contract on a network, the coin it books as and the decimal places of its
/// amounts.
/// </summary>
public sealed record KnownToken(WalletNetwork Network, string Contract, string Coin, int Decimals);
