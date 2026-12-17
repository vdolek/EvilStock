namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A choice of the kind filter of the transaction list.
/// </summary>
public enum JournalGroup
{
    Buys = 1,

    Sells = 2,

    Deposits = 3,

    Withdrawals = 4,

    Income = 5,

    Fees = 6,

    Transfers = 7,

    Other = 8,
}
