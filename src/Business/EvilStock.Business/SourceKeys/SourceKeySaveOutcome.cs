namespace EvilBrains.EvilStock.Business.SourceKeys;

public enum SourceKeySaveOutcome
{
    Saved = 1,

    /// <summary>
    /// The key has a shape the source never issues.
    /// </summary>
    Invalid = 2,

    /// <summary>
    /// The source refused the key.
    /// </summary>
    Rejected = 3,

    /// <summary>
    /// The source could not tell: unreachable, slow or answering otherwise.
    /// </summary>
    Unreachable = 4,

    /// <summary>
    /// The deployment has no key to encrypt it with.
    /// </summary>
    NoEncryptionKey = 5,
}
