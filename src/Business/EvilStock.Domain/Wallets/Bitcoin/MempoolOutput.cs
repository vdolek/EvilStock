using System.Text.Json.Serialization;

namespace EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

/// <summary>
/// An output; a script without an address, such as OP_RETURN, has none.
/// </summary>
public sealed record MempoolOutput(long Value, [property: JsonPropertyName("scriptpubkey_address")] string? ScriptpubkeyAddress = null);
