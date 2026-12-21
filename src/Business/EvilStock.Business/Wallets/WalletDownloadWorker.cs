using EvilBrains.EvilStock.Business.Downloads;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Wallets;

internal sealed class WalletDownloadWorker(
    IServiceScopeFactory scopes,
    IWalletDownloadSignal signal,
    IOptions<WalletOptions> options,
    TimeProvider clock,
    ILogger<WalletDownloadWorker> logger) : DownloadWorker<IWalletDownloadService>(scopes, signal, clock, logger)
{
    protected override bool PerUser => true;

    protected override TimeSpan FailureDelay => options.Value.Interval;

    protected override async Task Download(IWalletDownloadService downloads, bool requested, CancellationToken token)
    {
        await downloads.DownloadWallets(requested ? WalletDownloadTrigger.Manual : WalletDownloadTrigger.Scheduled, token);
    }
}
