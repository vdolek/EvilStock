namespace EvilBrains.EvilStock.Business.Accounts;

public enum AccountCreateFailure
{
    InvalidName = 0,

    DuplicateName = 1,

    /// <summary>
    /// An employee shares account without a stock.
    /// </summary>
    ShareMissing = 2,

    /// <summary>
    /// A stock given to an account of another platform.
    /// </summary>
    ShareNotAllowed = 3,

    /// <summary>
    /// Yahoo Finance does not know the stock or has no close for it.
    /// </summary>
    ShareNotFound = 4,

    ShareSourceUnavailable = 5,
}
