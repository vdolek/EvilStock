using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Business.SourceKeys;

internal interface ISourceKeyCipher
{
    /// <summary>
    /// Whether the deployment has the key that encrypts the keys of the sources.
    /// </summary>
    public bool Configured { get; }

    public byte[] Encrypt(KeySource source, SourceSecret secret);

    /// <summary>
    /// The secret, or none when the deployment has no key or another key encrypted it.
    /// </summary>
    public SourceSecret? Decrypt(KeySource source, byte[] encrypted);

    /// <summary>
    /// Encrypts a text that holds only together with <paramref name="associated"/>.
    /// </summary>
    public byte[] EncryptText(string text, string associated);

    /// <summary>
    /// The text, or none when the deployment has no key, another key encrypted it or the associated data differs.
    /// </summary>
    public string? DecryptText(byte[] encrypted, string associated);

    /// <summary>
    /// A keyed hash of the text, hex, which finds an encrypted duplicate; it needs the deployment's key.
    /// </summary>
    public string Fingerprint(string text);
}
