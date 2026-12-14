using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// An address as Blockscout reports it: its hash with the EIP-55 checksum and its balance in wei, none before its first
/// transaction.
/// </summary>
public sealed record BlockscoutAddress(string Hash, [property: JsonPropertyName("coin_balance")] string? CoinBalance = null);
