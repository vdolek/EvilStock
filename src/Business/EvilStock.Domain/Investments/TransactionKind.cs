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
}
