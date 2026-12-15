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
}
