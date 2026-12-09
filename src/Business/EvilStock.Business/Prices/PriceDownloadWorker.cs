using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// Downloads prices shortly after the start and then at every interval; every instance runs it, the database lock
/// lets one download.
/// </summary>
internal sealed class PriceDownloadWorker(IServiceScopeFactory scopes, IOptions<DownloadOptions> options, TimeProvider clock, ILogger<PriceDownloadWorker> logger) : BackgroundService
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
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
                // The next interval tries again.
                logger.LogError(exception, "Price download failed");
            }

            await Task.Delay(settings.Interval, clock, stoppingToken);
        }
    }
}
