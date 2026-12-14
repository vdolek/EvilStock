namespace EvilBrains.EvilStock.Domain.Tags;

/// <summary>
/// The name of a tag; names differ in letter case.
/// </summary>
public static class TagName
{
    public const int MaxLength = 50;

    /// <summary>
    /// The trimmed name, or <see langword="null"/> when nothing remains or it is longer than <see cref="MaxLength"/>.
    /// </summary>
    public static string? ParseOrDefault(string name)
    {
        var trimmed = name.Trim();

        return trimmed.Length is 0 or > MaxLength ? null : trimmed;
    }
}
