namespace EvilBrains.EvilStock.Domain.Investments;

public enum TransactionKind
{
    Deposit,

    Withdrawal,

    Buy,

    Sell,

    CurrencyExchange,

    Dividend,

    CapitalReturn,

    Fee,

    TransferOut,

    TransferIn,

    Interest,

    StockSplit,

    Reward,

    Exchange,

    /// <summary>
    /// Employee shares released to the holder; a deposit of the shares at their value of the day.
    /// </summary>
    Vesting,
}
