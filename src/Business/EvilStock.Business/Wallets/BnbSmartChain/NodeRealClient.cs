using System.Diagnostics;
using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Wallets.BnbSmartChain;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Wallets.BnbSmartChain;

/// <summary>
/// Calls the JSON-RPC methods of NodeReal's BNB Smart Chain node. The key is the path of every request; an error the
/// node answers is not passed on.
/// </summary>
internal sealed class NodeRealClient(HttpClient http, IOptions<WalletOptions> options) : INodeRealClient
{
    private const string BalanceOf = "0x70a08231";

    private const string Latest = "latest";

    private static readonly string[] Coins = [NodeRealTransfers.External, NodeRealTransfers.Internal];

    private static readonly string[] Tokens = [NodeRealTransfers.Token];

    public async Task<NodeRealPage> ListTransfers(string address, NodeRealDirection direction, IReadOnlyList<string>? contracts, string? pageKey, CancellationToken token)
    {
        var side = direction switch
        {
            NodeRealDirection.From => "fromAddress",
            NodeRealDirection.To => "toAddress",
            _ => throw new UnreachableException(),
        };
        var filter = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["category"] = contracts is null ? Coins : Tokens,
            [side] = address,
            ["order"] = "desc",
            ["maxCount"] = "0x" + NodeRealPage.MaxCount.ToString("x", CultureInfo.InvariantCulture),
        };

        // In a call that also lists transactions and calls, the contract filter drops them.
        if (contracts is not null)
            filter["contractAddresses"] = contracts;

        if (pageKey is not null)
            filter["pageKey"] = pageKey;

        return await this.Call<NodeRealPage>("nr_getAssetTransfers", [filter], token) ?? throw new JsonException("The transfers are empty.");
    }

    public async Task<string> GetBalance(string address, CancellationToken token)
    {
        return await this.Call<string>("eth_getBalance", [address, Latest], token) ?? throw new JsonException("The balance is empty.");
    }

    public async Task<string> GetTokenBalance(string contract, string address, CancellationToken token)
    {
        var owner = address[2..]
            .ToLowerInvariant()
            .PadLeft(64, '0');
        var call = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["to"] = contract,
            ["data"] = BalanceOf + owner,
        };

        return await this.Call<string>("eth_call", [call, Latest], token) ?? throw new JsonException("The balance is empty.");
    }

    private async Task<T?> Call<T>(string method, object[] parameters, CancellationToken token)
    {
        var key = options.Value.NodeRealApiKey ?? throw new InvalidOperationException("The NodeReal key is missing.");

        using var response = await http.PostAsJsonAsync(new Uri("v1/" + Uri.EscapeDataString(key), UriKind.Relative), new { jsonrpc = "2.0", id = 1, method, @params = parameters }, token);

        response.EnsureSuccessStatusCode();

        var answer = await response.Content.ReadFromJsonAsync<JsonRpcResponse<T>>(SourceJson.Options, token) ?? throw new JsonException("The answer is empty.");

        return answer.Error is null ? answer.Result : throw new HttpRequestException("The node refused the call.");
    }
}
