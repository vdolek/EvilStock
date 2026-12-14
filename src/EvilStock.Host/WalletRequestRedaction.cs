using System.Diagnostics;
using EvilBrains.EvilStock.Business.Wallets;
using OpenTelemetry;

namespace EvilBrains.EvilStock.Host;

/// <summary>
/// Cuts the path from the span of a request to a wallet source, as the path holds an address or a key.
/// </summary>
internal sealed class WalletRequestRedaction : BaseProcessor<Activity>
{
    private static readonly HashSet<string> Hosts = WalletHosts.All.Select(static uri => uri.Host).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public override void OnEnd(Activity data)
    {
        if (data.GetTagItem("server.address") is string host && Hosts.Contains(host))
            data.SetTag("url.full", $"https://{host}/");
    }
}
