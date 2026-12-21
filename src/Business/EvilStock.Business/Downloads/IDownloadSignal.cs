namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// Asks the background download of this instance to run before its next check, for one user or for every user, and
/// tells whether it runs for a user.
/// </summary>
internal interface IDownloadSignal
{
    /// <summary>
    /// Whether the user's download runs or was asked for; <see langword="null"/> is a download of no user.
    /// </summary>
    public bool IsRunning(Guid? userId);

    /// <summary>
    /// Asks for the user's download; <see langword="null"/> asks for every user's.
    /// </summary>
    public void Request(Guid? userId);

    public void MarkRunning(Guid? userId, bool value);

    /// <summary>
    /// The worker is through with the user's turn of the requests the last wait answered; until then the request shows
    /// as running.
    /// </summary>
    public void Release(Guid? userId);

    /// <summary>
    /// The worker is through with every turn of the requests the last wait answered.
    /// </summary>
    public void ReleaseAll();

    /// <summary>
    /// Waits for a request or the timeout, whichever comes first; answers who asked meanwhile.
    /// </summary>
    public Task<DownloadRequests> Wait(TimeSpan timeout, TimeProvider clock, CancellationToken token);
}
