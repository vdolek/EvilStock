using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Api.Contract.Sources;

/// <summary>
/// The state of one source of data.
/// </summary>
public sealed record SourceStatusItem
{
    public required ImportPage Page { get; init; }

    /// <summary>
    /// The names of the source's accounts; none for prices.
    /// </summary>
    public required IReadOnlyList<string> Accounts { get; init; }

    /// <summary>
    /// The newest upload or download of the source; none before the first or for an account entered by hand.
    /// </summary>
    public ImportRunItem? LastRun { get; init; }

    /// <summary>
    /// The oldest day of data of the source's accounts: the day of an account's last upload or download that was not
    /// deleted and did not fail, today for an account entered by hand; none for prices or without data.
    /// </summary>
    public DateOnly? DataAsOf { get; init; }

    /// <summary>
    /// The next scheduled download of a source that downloads on its own.
    /// </summary>
    public DateTime? NextDownload { get; init; }

    /// <summary>
    /// Whether a source that downloads on its own can download: the key is set or an address is entered.
    /// </summary>
    public required bool CanDownload { get; init; }
}
