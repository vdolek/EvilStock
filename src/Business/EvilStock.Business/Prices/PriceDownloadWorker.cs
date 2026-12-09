using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// Asks for a scheduled download every minute; the download runs once the last one of any instance started an
/// interval ago. Every instance runs it, the database lock lets one download.
/// </summary>
internal sealed class PriceDownloadWorker(IServiceScopeFactory scopes, IOptions<DownloadOptions> options, TimeProvider clock, ILogger<PriceDownloadWorker> logger) : BackgroundService
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
            return;

        await Task.Delay(StartDelay, clock, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var downloads = scope.ServiceProvider.GetRequiredService<IPriceDownloadService>();

                await downloads.DownloadPrices(PriceDownloadTrigger.Scheduled, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A download that could not record its run waits an interval, not a check.
                logger.LogError(exception, "Price download failed");
                await Task.Delay(options.Value.Interval, clock, stoppingToken);
            }

            await Task.Delay(CheckInterval, clock, stoppingToken);
        }
    }
}
