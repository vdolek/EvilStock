using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Business.Wallets.Xrp;

internal sealed record XrplAccountInfo([property: JsonPropertyName("account_data")] XrplAccountData? AccountData = null, string? Error = null);
