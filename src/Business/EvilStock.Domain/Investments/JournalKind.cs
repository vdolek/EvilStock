namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What a row of the transaction list is to the user.
/// </summary>
public enum JournalKind
{
    Buy,

    Sell,

    Deposit,

    Withdrawal,

    Dividend,

    CapitalReturn,

    Interest,

    Reward,

    Fee,

    /// <summary>
    /// A paired transfer: one row from the source portfolio to the target.
    /// </summary>
    Transfer,

    /// <summary>
    /// One coin given for another.
    /// </summary>
    Exchange,

    CurrencyExchange,

    StockSplit,

    Vesting,

    StakingReward,

    SpinOff,

    Merger,
}
