namespace EvilBrains.EvilStock.Data.Locks;

/// <summary>
/// A lock shared by every instance of the application.
/// </summary>
public interface IDistributedLock
{
    /// <summary>
    /// The lock, held until the handle is disposed, or <see langword="null"/> without waiting while another holds it.
    /// </summary>
    public Task<IAsyncDisposable?> TryAcquire(LockName name, CancellationToken token);

    /// <summary>
    /// Waits for the lock and holds it until the current transaction ends.
    /// </summary>
    public Task AcquireForTransaction(LockName name, CancellationToken token);
}
