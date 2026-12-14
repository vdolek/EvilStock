using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// An address as the Esplora API of blockstream.info reports it; <c>ChainStats</c> counts confirmed transactions only.
/// </summary>
public sealed record MempoolAddress([property: JsonPropertyName("chain_stats")] MempoolStats ChainStats);
