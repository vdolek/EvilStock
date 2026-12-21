using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// Keeps the configured time, or the longer one the host needs, between two requests to one host, so a public source does not refuse the download.
/// </summary>
internal sealed class WalletRequestSpacing(IOptions<WalletOptions> options, TimeProvider clock) : IWalletRequestSpacing
{
    private readonly ConcurrentDictionary<string, Host> hosts = new(StringComparer.OrdinalIgnoreCase);

    public async Task Wait(string host, CancellationToken token)
    {
        var state = this.hosts.GetOrAdd(WalletHosts.SpacingKey(host), static _ => new Host());

        await state.Gate.WaitAsync(token);

        try
        {
            var least = WalletHosts.LeastSpacing(host);
            var wait = state.Last + (least > options.Value.RequestSpacing ? least : options.Value.RequestSpacing) - clock.GetUtcNow();

            if (wait > TimeSpan.Zero)
                await Task.Delay(wait, clock, token);

            state.Last = clock.GetUtcNow();
        }
        finally
        {
            state.Gate.Release();
        }
    }

    private sealed class Host
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);

        public DateTimeOffset Last { get; set; } = DateTimeOffset.MinValue;
    }
}
