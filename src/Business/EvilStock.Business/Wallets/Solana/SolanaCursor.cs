using System.Text.Json;

namespace EvilBrains.EvilStock.Business.Wallets.Solana;

/// <summary>
/// The newest transaction the last download of an address read; the next one reads the newer ones.
/// </summary>
internal sealed record SolanaCursor(string Signature)
{
    /// <summary>
    /// The newest transaction read; none reads the address whole, as does a cursor of another shape.
    /// </summary>
    public static string? SignatureOrDefault(string? cursor)
    {
        if (cursor is null)
            return null;

        try
        {
            return JsonSerializer.Deserialize<SolanaCursor>(cursor)?.Signature;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
