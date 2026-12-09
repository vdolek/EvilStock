namespace EvilBrains.EvilStock.Api.Contract.Prices;

public sealed record PriceDownloadStateItem
{
    /// <summary>
    /// ČNB, then Yahoo.
    /// </summary>
    public required IReadOnlyList<PriceSourceStateItem> Sources { get; init; }

    /// <summary>
    /// How often the downloads run; none while scheduled downloads are off.
    /// </summary>
    public int? IntervalMinutes { get; init; }

    /// <summary>
    /// The start of the last download plus the interval; none while scheduled downloads are off or before the first download.
    /// </summary>
    public DateTime? NextDownload { get; init; }

    /// <summary>
    /// Whether an import added transactions after the last download started, so a download is about to run or running;
    /// never while scheduled downloads are off.
    /// </summary>
    public required bool Pending { get; init; }
}
