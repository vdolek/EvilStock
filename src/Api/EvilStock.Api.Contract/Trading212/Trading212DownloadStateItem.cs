using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Api.Contract.Trading212;

public sealed record Trading212DownloadStateItem
{
    /// <summary>
    /// Whether the deployment holds the key; without it there is no download.
    /// </summary>
    public required bool Configured { get; init; }

    public ImportRunItem? LastRun { get; init; }

    /// <summary>
    /// The start of the last download plus the interval; none before the first download or without the key.
    /// </summary>
    public DateTime? NextDownload { get; init; }

    /// <summary>
    /// Whether this instance is downloading or about to start a download asked for.
    /// </summary>
    public required bool Running { get; init; }
}
