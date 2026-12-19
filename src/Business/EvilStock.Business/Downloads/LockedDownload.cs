using EvilBrains.EvilStock.Business.Lock;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// Runs a download under its lock, one instance at a time, and stops it once the lock is lost.
/// </summary>
internal static class LockedDownload
{
    /// <summary>
    /// The download's result, or <see langword="null"/> when another instance holds the lock or a scheduled download is
    /// not due, checked again once the lock is held.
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
        if (scheduled && !await isDue(token))
            return null;

        await using var held = await locks.TryAcquire(name, token);

        if (held is null)
        {
            logger.LogInformation("Download {Lock} skipped: another instance is downloading", name);

            return null;
        }

        using var whileHeld = CancellationTokenSource.CreateLinkedTokenSource(token, held.Lost);

        if (scheduled && !await isDue(whileHeld.Token))
            return null;

        return await download(whileHeld.Token);
    }

    /// <summary>
    /// Whether the download ran; see the overload with a result.
    /// </summary>
    public static async Task<bool> Run(
        IDistributedLock locks,
        LockName name,
        bool scheduled,
        Func<CancellationToken, Task<bool>> isDue,
        Func<CancellationToken, Task> download,
        ILogger logger,
        CancellationToken token)
    {
        var ran = await Run(
            locks,
            name,
            scheduled,
            isDue,
            async downloadToken =>
            {
                await download(downloadToken);

                return Ran;
            },
            logger,
            token);

        return ran is not null;
    }

    private static readonly object Ran = new();
}
