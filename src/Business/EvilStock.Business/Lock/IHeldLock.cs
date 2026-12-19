namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// A lock held until disposed.
/// </summary>
internal interface IHeldLock : IAsyncDisposable
{
    /// <summary>
    /// Cancelled once the connection that holds the lock is found broken.
    /// </summary>
    public CancellationToken Lost { get; }
}
