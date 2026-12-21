using EvilBrains.EvilStock.Business.Downloads;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Trading212;

internal sealed class Trading212DownloadWorker(
    IServiceScopeFactory scopes,
    ITrading212DownloadSignal signal,
    IOptions<Trading212Options> options,
    TimeProvider clock,
    ILogger<Trading212DownloadWorker> logger) : DownloadWorker<ITrading212DownloadService>(scopes, signal, clock, logger)
{
    protected override bool PerUser => true;

    protected override TimeSpan FailureDelay => options.Value.Interval;

    protected override async Task Download(ITrading212DownloadService downloads, bool requested, CancellationToken token)
    {
        await downloads.DownloadTrading212(requested ? Trading212DownloadTrigger.Manual : Trading212DownloadTrigger.Scheduled, token);
    }
}
