namespace EvilBrains.EvilStock.Domain.SourceKeys;

/// <summary>
/// The shape of a key a source accepts; a key goes into a header or a path, so it holds no space or control character.
/// </summary>
public static class SourceKeyFormat
{
    public const int MaxLength = 200;

    public const int NodeRealMaxLength = 128;

    public const int HintLength = 3;

    public static bool IsTrading212Part(string value)
    {
        return value.Length is > 0 and <= MaxLength && value.All(static character => character is > ' ' and <= '~' and not ':');
    }

    public static bool IsNodeRealKey(string value)
    {
        return value.Length is > 0 and <= NodeRealMaxLength && value.All(char.IsAsciiLetterOrDigit);
    }

    /// <summary>
    /// The last characters of the key that the user sees; a key no longer than twice that shows none.
    /// </summary>
    public static string Hint(string apiKey)
    {
        return apiKey.Length > 2 * HintLength ? apiKey[^HintLength..] : "";
    }
}
