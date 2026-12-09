namespace EvilBrains.EvilStock.Business.Prices;

public enum PriceDownloadTrigger
{
    /// <summary>
    /// Asked for by the user; runs whenever no other instance is downloading.
    /// </summary>
    Manual = 0,

    /// <summary>
    /// The background run; skipped within a minute of the last download.
    /// </summary>
    Scheduled = 1,
}
