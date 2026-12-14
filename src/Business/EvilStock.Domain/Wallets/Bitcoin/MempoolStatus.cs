using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

public sealed record MempoolStatus(bool Confirmed, [property: JsonPropertyName("block_time")] long? BlockTime = null);
