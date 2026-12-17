namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A choice of the kind filter of the transaction list.
/// </summary>
public enum JournalGroup
{
    Buys,

    Sells,

    Deposits,

    Withdrawals,

    Income,

    Fees,

    Transfers,

    Other,
}
