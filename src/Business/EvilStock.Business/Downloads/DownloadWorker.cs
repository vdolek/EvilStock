using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// Checks every minute whether a scheduled download is due, and runs one at once for whoever asked. Every instance runs it,
/// the database lock lets one download.
/// </summary>
internal abstract class DownloadWorker<TDownloads>(IServiceScopeFactory scopes, IDownloadSignal signal, TimeProvider clock, ILogger logger)
    : BackgroundService
    where TDownloads : notnull
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    protected virtual bool Enabled => true;

    /// <summary>
    /// Whether the download reads a user's data and so runs once for every user, as that user.
    /// </summary>
    protected virtual bool PerUser => false;

    /// <summary>
    /// How long a download that could not record its run waits.
    /// </summary>
    protected abstract TimeSpan FailureDelay { get; }

    protected abstract Task Download(TDownloads downloads, bool requested, CancellationToken token);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!this.Enabled)
            return;

        var requests = await signal.Wait(StartDelay, clock, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var failed = false;

            foreach (var userId in await this.ListUsers(stoppingToken))
            {
                failed |= !await this.TryDownload(userId, requests.Includes(userId), stoppingToken);
                signal.Release(userId);
            }

            signal.ReleaseAll();

            if (failed)
                await Task.Delay(this.FailureDelay, clock, stoppingToken);

            requests = await signal.Wait(CheckInterval, clock, stoppingToken);
        }
    }

    /// <summary>
    /// Every user for a download per user, otherwise one run as nobody.
    /// </summary>
    private async Task<List<Guid?>> ListUsers(CancellationToken token)
    {
        if (!this.PerUser)
            return [null];

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            return await dbContext.Users
                .OrderBy(static user => user.Created)
                .Select(static user => (Guid?)user.Id)
                .ToListAsync(token);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            logger.LogError(exception, "Download failed: the users could not be listed");

            return [];
        }
    }

    private async Task<bool> TryDownload(Guid? userId, bool requested, CancellationToken token)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            using var entered = userId is { } id ? scope.ServiceProvider.GetRequiredService<IUserContext>().Enter(id) : null;
            var downloads = scope.ServiceProvider.GetRequiredService<TDownloads>();

            await this.Download(downloads, requested, token);

            return true;
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            logger.LogError(exception, "Download failed for user {UserId}", userId);

            return false;
        }
    }
}
