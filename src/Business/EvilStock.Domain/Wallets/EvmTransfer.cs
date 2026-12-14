namespace EvilBrains.EvilStock.Domain.Wallets;

/// <summary>
/// A coin or token moved within a confirmed transaction of an EVM network; <c>From</c> or <c>To</c> is none where the
/// source does not name it.
/// </summary>
public sealed record EvmTransfer(string TransactionId, DateOnly Day, string Coin, string? From, string? To, decimal Quantity);
