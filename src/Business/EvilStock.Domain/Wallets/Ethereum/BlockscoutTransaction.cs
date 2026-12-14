using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// A transaction of the address; a pending one has no block. <c>Status</c> is <c>ok</c> for one that succeeded.
/// </summary>
public sealed record BlockscoutTransaction(
    string Hash,
    string Value,
    BlockscoutAccount From,
    [property: JsonPropertyName("block_number")] long? BlockNumber = null,
    DateTimeOffset? Timestamp = null,
    string? Status = null,
    BlockscoutFee? Fee = null,
    BlockscoutAccount? To = null);
