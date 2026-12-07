namespace EvilBrains.EvilStock.Domain.Greetings;

public static class GreetingText
{
    public const int MaxLength = 200;

    /// <summary>
    /// The trimmed text, or <see langword="null"/> when nothing remains or it is longer than <see cref="MaxLength"/>.
    /// </summary>
    public static string? ParseOrDefault(string text)
    {
        var trimmed = text.Trim();

        return trimmed.Length is 0 or > MaxLength ? null : trimmed;
    }
}
