using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// A call within a transaction that moves ether; the call of index 0 is the transaction itself.
/// </summary>
public sealed record BlockscoutInternalTransaction(
    [property: JsonPropertyName("transaction_hash")] string TransactionHash,
    [property: JsonPropertyName("block_number")] long BlockNumber,
    DateTimeOffset Timestamp,
    bool Success,
    string Value,
    int Index,
    BlockscoutAccount? To = null,
    BlockscoutAccount? From = null);
