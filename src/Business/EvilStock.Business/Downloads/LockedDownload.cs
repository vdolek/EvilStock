using EvilBrains.EvilStock.Business.Lock;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// Runs a download under its lock, one instance at a time, and stops it once the lock is lost.
/// </summary>
internal static class LockedDownload
{
    /// <summary>
    /// Skips the download while another instance holds the lock, and a scheduled one that is not due, checked again
    /// once the lock is held.
    /// </summary>
    public static async Task Run(
        IDistributedLock locks,
        LockName name,
        bool scheduled,
        Func<CancellationToken, Task<bool>> isDue,
        Func<CancellationToken, Task> download,
        ILogger logger,
        CancellationToken token)
    {
        if (scheduled && !await isDue(token))
            return;

        await using var held = await locks.TryAcquire(name, token);

        if (held is null)
        {
            logger.LogInformation("Download {Lock} skipped: another instance is downloading", name);

            return;
        }

        using var whileHeld = CancellationTokenSource.CreateLinkedTokenSource(token, held.Lost);

        if (scheduled && !await isDue(whileHeld.Token))
            return;

        await download(whileHeld.Token);
    }

    /// <summary>
    /// The download's result, or <see langword="null"/> when it was skipped.
    /// </summary>
    public static async Task<TResult?> Run<TResult>(
        IDistributedLock locks,
        LockName name,
        bool scheduled,
        Func<CancellationToken, Task<bool>> isDue,
        Func<CancellationToken, Task<TResult>> download,
        ILogger logger,
        CancellationToken token)
        where TResult : class
    {
        TResult? result = null;

        await Run(
            locks,
            name,
            scheduled,
            isDue,
            async downloadToken =>
            {
                result = await download(downloadToken);
            },
            logger,
            token);

        return result;
    }
}
