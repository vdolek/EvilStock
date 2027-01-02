namespace EvilBrains.EvilStock.Business.Accounts;

public enum AccountFailure
{
    NotFound,

    InvalidName,

    DuplicateName,

    /// <summary>
    /// The Trading 212 download finds its account by the configured name.
    /// </summary>
    NotRenamable,

    /// <summary>
    /// A download holds the lock a delete of the account needs.
    /// </summary>
    DownloadRunning,
}
