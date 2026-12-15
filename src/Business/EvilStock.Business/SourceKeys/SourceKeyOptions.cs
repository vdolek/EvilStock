namespace EvilBrains.EvilStock.Business.SourceKeys;

/// <summary>
/// The key that encrypts the keys of the sources: 32 bytes in Base64. Blank counts as unset, and then no key of a source
/// is saved or read. A class, so no generated text prints the key.
/// </summary>
public sealed class SourceKeyOptions
{
    public const string Section = "EvilBrains:EvilStock:SourceKeys";

    public const int KeyBytes = 32;

    public string? EncryptionKey
    {
        get;
        init => field = string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static bool IsValid(SourceKeyOptions options)
    {
        if (options.EncryptionKey is not { } key)
            return true;

        var bytes = new byte[KeyBytes + 1];

        return Convert.TryFromBase64String(key, bytes, out var written) && written == KeyBytes;
    }
}
