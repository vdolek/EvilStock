using System.Text.Json;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// The newest block whose transactions the last download of an address read; the next one reads from it on.
/// </summary>
internal sealed record BlockCursor(long Block)
{
    /// <summary>
    /// The block to read from; none reads the address whole, as does a cursor of another shape.
    /// </summary>
    public static long? FromOrDefault(string? cursor)
    {
        if (cursor is null)
            return null;

        try
        {
            return JsonSerializer.Deserialize<BlockCursor>(cursor)?.Block;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Next(long? from, IEnumerable<long> blocks)
    {
        return JsonSerializer.Serialize(new BlockCursor(blocks.Append(from ?? 0).Max()));
    }
}
