namespace EvilBrains.EvilStock.Business.Trading212;

public enum Trading212EventFailure
{
    /// <summary>
    /// The event does not exist, or its items wait no more.
    /// </summary>
    NotFound,

    DownloadRunning,

    SourceTitleNotHeld,

    NewTitleUnknown,

    CostPercentOutOfRange,

    QuantityOutOfRange,
}
