using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Ethereum;

public sealed record BlockscoutToken([property: JsonPropertyName("address_hash")] string AddressHash);
