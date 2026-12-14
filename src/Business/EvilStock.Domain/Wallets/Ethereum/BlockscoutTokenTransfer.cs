using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

/// <summary>
/// A transfer of a token within a transaction; <c>Total.Value</c> is in the token's smallest unit.
/// </summary>
public sealed record BlockscoutTokenTransfer(
    [property: JsonPropertyName("transaction_hash")] string TransactionHash,
    [property: JsonPropertyName("block_number")] long BlockNumber,
    DateTimeOffset Timestamp,
    BlockscoutToken Token,
    BlockscoutTotal Total,
    BlockscoutAccount? From = null,
    BlockscoutAccount? To = null);
