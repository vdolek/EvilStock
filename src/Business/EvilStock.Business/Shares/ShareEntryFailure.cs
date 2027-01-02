namespace EvilBrains.EvilStock.Business.Shares;

public enum ShareEntryFailure
{
    AccountNotFound,

    NotEmployeeSharesAccount,

    EntryNotFound,

    /// <summary>
    /// The day lies before the first day of the evidence or after today.
    /// </summary>
    DayOutOfRange,

    QuantityTooPrecise,

    PriceTooPrecise,

    FeeTooPrecise,

    FeeNotBelowProceeds,

    /// <summary>
    /// The account would hold more shares than one entry may add.
    /// </summary>
    HoldingAboveLimit,
}
