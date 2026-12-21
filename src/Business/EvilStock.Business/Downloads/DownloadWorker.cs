using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// Checks every minute whether a scheduled download is due, and runs one at once when asked. Every instance runs it,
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
    /// How long a download that could not record its run waits.
    /// </summary>
    protected abstract TimeSpan FailureDelay { get; }

    protected abstract Task Download(TDownloads downloads, bool requested, CancellationToken token);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!this.Enabled)
            return;

        var requested = await signal.Wait(StartDelay, clock, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var downloads = scope.ServiceProvider.GetRequiredService<TDownloads>();

                await this.Download(downloads, requested, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Download failed");
                await Task.Delay(this.FailureDelay, clock, stoppingToken);
            }

            requested = await signal.Wait(CheckInterval, clock, stoppingToken);
        }
    }
}
