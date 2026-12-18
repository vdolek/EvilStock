using System.Diagnostics;
using EvilBrains.EvilStock.Business.Wallets;
using OpenTelemetry;

namespace EvilBrains.EvilStock.Host;

/// <summary>
/// Names the span of an outgoing request by its method, host and path. A request to a wallet source keeps only the
/// known words of its path and no path in its URL, as the rest holds an address or a key.
/// </summary>
internal sealed class OutgoingRequestSpans : BaseProcessor<Activity>
{
    private const string Masked = "…";

    private static readonly HashSet<string> WalletHostNames = WalletHosts.All.Select(static uri => uri.Host).ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> WalletPathWords = new(
        ["api", "v1", "v2", "address", "addresses", "txs", "chain", "transactions", "internal-transactions", "token-transfers", "token-balances"],
        StringComparer.Ordinal);

    public override void OnEnd(Activity data)
    {
        if (!string.Equals(data.OperationName, "System.Net.Http.HttpRequestOut", StringComparison.Ordinal)
            || data.GetTagItem("url.full") is not string url
            || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return;
        }

        var method = data.GetTagItem("http.request.method") as string ?? data.DisplayName;

        if (!WalletHostNames.Contains(uri.Host))
        {
            data.DisplayName = $"{method} {uri.Host}{uri.AbsolutePath}";

            return;
        }

        var path = string.Join('/', uri.AbsolutePath.Split('/').Select(static segment => segment.Length == 0 || WalletPathWords.Contains(segment) ? segment : Masked));

        data.DisplayName = $"{method} {uri.Host}{path}";
        data.SetTag("url.full", $"https://{uri.Host}/");
    }
}
