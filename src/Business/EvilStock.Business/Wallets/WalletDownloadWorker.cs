using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// Checks every minute whether a scheduled download is due, and runs one at once when asked. Every instance runs it,
/// the database lock lets one download.
/// </summary>
internal sealed class WalletDownloadWorker(
    IServiceScopeFactory scopes,
    WalletDownloadSignal signal,
    IOptions<WalletOptions> options,
    TimeProvider clock,
    ILogger<WalletDownloadWorker> logger) : BackgroundService
{
    private static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var requested = await signal.Wait(StartDelay, clock, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var downloads = scope.ServiceProvider.GetRequiredService<IWalletDownloadService>();

                await downloads.DownloadWallets(requested ? WalletDownloadTrigger.Manual : WalletDownloadTrigger.Scheduled, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                // A download that could not record its run waits an interval, not a check.
                logger.LogError("Wallet download failed: {ExceptionType}", exception.GetType().Name);
                await Task.Delay(options.Value.Interval, clock, stoppingToken);
            }

            requested = await signal.Wait(CheckInterval, clock, stoppingToken);
        }
    }
}
