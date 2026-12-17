namespace EvilBrains.EvilStock.Business.Accounts;

public enum AccountCreateFailure
{
    InvalidName,

    DuplicateName,

    /// <summary>
    /// An employee shares account without a stock.
    /// </summary>
    ShareMissing,

    /// <summary>
    /// A stock given to an account of another platform.
    /// </summary>
    ShareNotAllowed,

    /// <summary>
    /// Yahoo Finance does not know the stock or has no close for it.
    /// </summary>
    ShareNotFound,

    ShareSourceUnavailable,
}
