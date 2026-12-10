namespace EvilBrains.EvilStock.Business.Transfers;

public enum TransferDecisionOutcome
{
    Done = 0,

    NotFound = 1,

    /// <summary>
    /// The transfer is paired or already confirmed.
    /// </summary>
    NotOpen = 2,

    /// <summary>
    /// The two transfers are not a coin given and another coin received by one account on the same day or the next.
    /// </summary>
    NotExchangeable = 3,

    NotConfirmed = 4,
}
