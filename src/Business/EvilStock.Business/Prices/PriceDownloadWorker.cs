using EvilBrains.EvilStock.Business.Downloads;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// Asks for a scheduled download every minute, and at once when an import of this instance added transactions; the
/// download runs once due.
/// </summary>
internal sealed class PriceDownloadWorker(
    IServiceScopeFactory scopes,
    IPriceDownloadSignal signal,
    IOptions<DownloadOptions> options,
    TimeProvider clock,
    ILogger<PriceDownloadWorker> logger) : DownloadWorker<IPriceDownloadService>(scopes, signal, clock, logger)
{
    protected override bool Enabled => options.Value.Enabled;

    protected override TimeSpan FailureDelay => options.Value.Interval;

    protected override async Task Download(IPriceDownloadService downloads, bool requested, CancellationToken token)
    {
        await downloads.DownloadPrices(PriceDownloadTrigger.Scheduled, token);
    }
}
