namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// Asks the background download of this instance to run before its next check, and tells whether it runs.
/// </summary>
internal interface IDownloadSignal
{
    /// <summary>
    /// Whether a download runs or was asked for.
    /// </summary>
    public bool Running { get; }

    public void Request();

    public void MarkRunning(bool value);

    /// <summary>
    /// Waits for a request or the timeout, whichever comes first; answers whether a request came.
    /// </summary>
    public Task<bool> Wait(TimeSpan timeout, TimeProvider clock, CancellationToken token);
}
