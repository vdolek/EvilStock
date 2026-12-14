namespace EvilBrains.EvilStock.Domain.Tags;

/// <summary>
/// The name of a tag; names differ in letter case.
/// </summary>
public static class TagName
{
    public const int MaxLength = 50;

    /// <summary>
    /// The longest name a request carries, surrounding spaces included.
    /// </summary>
    public const int InputMaxLength = 200;

    /// <summary>
    /// The trimmed name, or <see langword="null"/> when nothing remains it is longer than <see cref="MaxLength"/> or it holds a control character.
    /// </summary>
    public static string? ParseOrDefault(string name)
    {
        var trimmed = name.Trim();

        return trimmed.Length is 0 or > MaxLength || trimmed.Any(char.IsControl) ? null : trimmed;
    }
}
