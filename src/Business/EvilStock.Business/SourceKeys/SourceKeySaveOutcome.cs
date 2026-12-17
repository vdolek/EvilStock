namespace EvilBrains.EvilStock.Business.SourceKeys;

public enum SourceKeySaveOutcome
{
    Saved,

    /// <summary>
    /// The key has a shape the source never issues.
    /// </summary>
    Invalid,

    /// <summary>
    /// The source refused the key.
    /// </summary>
    Rejected,

    /// <summary>
    /// The source could not tell: unreachable, slow or answering otherwise.
    /// </summary>
    Unreachable,

    /// <summary>
    /// The deployment has no key to encrypt it with.
    /// </summary>
    NoEncryptionKey,
}
