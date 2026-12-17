namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What a row of the transaction list is to the user.
/// </summary>
public enum JournalKind
{
    Buy = 1,

    Sell = 2,

    Deposit = 3,

    Withdrawal = 4,

    Dividend = 5,

    CapitalReturn = 6,

    Interest = 7,

    Reward = 8,

    Fee = 9,

    /// <summary>
    /// A paired transfer: one row from the source portfolio to the target.
    /// </summary>
    Transfer = 10,

    /// <summary>
    /// One coin given for another.
    /// </summary>
    Exchange = 11,

    CurrencyExchange = 12,

    StockSplit = 13,

    Vesting = 14,
}
