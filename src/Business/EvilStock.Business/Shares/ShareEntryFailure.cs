namespace EvilBrains.EvilStock.Business.Shares;

public enum ShareEntryFailure
{
    AccountNotFound = 0,

    NotIbiAccount = 1,

    EntryNotFound = 2,

    /// <summary>
    /// The day lies before the first day of the evidence or after today.
    /// </summary>
    DayOutOfRange = 3,

    PriceTooPrecise = 4,

    FeeTooPrecise = 5,

    FeeNotBelowProceeds = 6,

    /// <summary>
    /// At the end of some day the account would hold fewer than no shares.
    /// </summary>
    HoldingBelowZero = 7,

    /// <summary>
    /// The account would hold more shares than one entry may add.
    /// </summary>
    HoldingAboveLimit = 8,
}
