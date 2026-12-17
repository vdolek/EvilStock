namespace EvilBrains.EvilStock.Business.Shares;

public enum ShareEntryFailure
{
    AccountNotFound = 0,

    NotEmployeeSharesAccount = 1,

    EntryNotFound = 2,

    /// <summary>
    /// The day lies before the first day of the evidence or after today.
    /// </summary>
    DayOutOfRange = 3,

    PriceTooPrecise = 4,

    FeeTooPrecise = 5,

    FeeNotBelowProceeds = 6,

    /// <summary>
    /// The account would hold more shares than one entry may add.
    /// </summary>
    HoldingAboveLimit = 7,
}
