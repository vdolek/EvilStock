namespace EvilBrains.EvilStock.Business.SourceKeys;

public enum SourceKeyCheckOutcome
{
    Accepted = 1,

    Rejected = 2,

    Unreachable = 3,

    /// <summary>
    /// No key is saved, or it cannot be decrypted.
    /// </summary>
    NotSet = 4,
}
