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
        ["api", "v2", "address", "addresses", "txs", "chain", "transactions", "internal-transactions", "token-transfers", "token-balances"],
        StringComparer.Ordinal);

    public override void OnEnd(Activity data)
    {
        if (!string.Equals(data.OperationName, "System.Net.Http.HttpRequestOut", StringComparison.Ordinal))
            return;

        var method = data.GetTagItem("http.request.method") as string ?? data.DisplayName;
        var uri = data.GetTagItem("url.full") is string url && Uri.TryCreate(url, UriKind.Absolute, out var parsed) ? parsed : null;

        if (data.GetTagItem("server.address") is string host && WalletHostNames.Contains(host))
        {
            data.DisplayName = $"{method} {host}{WalletPath(host, uri)}";
            data.SetTag("url.full", $"https://{host}/");
        }
        else if (uri is not null)
        {
            data.DisplayName = $"{method} {uri.Host}{uri.AbsolutePath}";
        }
    }

    private static string WalletPath(string host, Uri? uri)
    {
        if (uri is null || !string.Equals(uri.Host, host, StringComparison.OrdinalIgnoreCase))
            return "";

        // The key is the whole path after the version.
        if (string.Equals(host, WalletHosts.NodeReal.Host, StringComparison.OrdinalIgnoreCase))
            return "/v1/" + Masked;

        return string.Join('/', uri.AbsolutePath.Split('/').Select(static segment => segment.Length == 0 || WalletPathWords.Contains(segment) ? segment : Masked));
    }
}
