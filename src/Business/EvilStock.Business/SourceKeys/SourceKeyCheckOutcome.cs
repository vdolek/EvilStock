namespace EvilBrains.EvilStock.Business.SourceKeys;

public enum SourceKeyCheckOutcome
{
    Accepted,

    Rejected,

    Unreachable,

    /// <summary>
    /// No key is saved, or it cannot be decrypted.
    /// </summary>
    NotSet,
}
