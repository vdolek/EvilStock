namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// A lock held until disposed.
/// </summary>
internal interface IHeldLock : IAsyncDisposable
{
    /// <summary>
    /// Cancelled once the lock is lost with its connection; work under the lock stops on it.
    /// </summary>
    public CancellationToken Lost { get; }
}
