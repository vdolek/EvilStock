namespace EvilBrains.EvilStock.Business.Transfers;

public enum TransferDecisionOutcome
{
    Done,

    NotFound,

    /// <summary>
    /// The transfer is paired or already confirmed.
    /// </summary>
    NotOpen,

    /// <summary>
    /// The two transfers are not a coin given and another coin received by one account on the same day or the next.
    /// </summary>
    NotExchangeable,

    NotConfirmed,
}
