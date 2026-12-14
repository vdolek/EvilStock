namespace EvilBrains.EvilStock.Domain.Investments;

public enum TransactionKind
{
    Deposit = 1,

    Withdrawal = 2,

    Buy = 3,

    Sell = 4,

    CurrencyExchange = 5,

    Dividend = 6,

    CapitalReturn = 7,

    Fee = 8,

    TransferOut = 9,

    TransferIn = 10,

    Interest = 11,

    StockSplit = 12,

    Reward = 13,

    Exchange = 14,

    /// <summary>
    /// Employee shares released to the holder; a deposit of the shares at their value of the day.
    /// </summary>
    Vesting = 15,
}
