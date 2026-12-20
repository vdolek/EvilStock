using System.Diagnostics;
using System.Net;
using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Wallets.NodeReal;

namespace EvilBrains.EvilStock.Business.Wallets.NodeReal;

/// <summary>
/// Calls the JSON-RPC methods of NodeReal's node of a network. The key is the path of every request; an error the node
/// answers is not passed on.
/// </summary>
internal sealed class NodeRealClient(HttpClient http, ISourceKeyStore keys) : INodeRealClient
{
    private const string BalanceOf = "0x70a08231";

    private const string Latest = "latest";

    private static readonly string[] Coins = [NodeRealTransfers.External, NodeRealTransfers.Internal];

    private static readonly string[] Tokens = [NodeRealTransfers.Token];

    private string? savedKey;

    public async Task<NodeRealPage> ListTransfers(NodeRealChain chain, string address, NodeRealDirection direction, IReadOnlyList<string>? contracts, string? pageKey, CancellationToken token)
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

        return await this.Call<NodeRealPage>(chain, "nr_getAssetTransfers", [filter], token) ?? throw new JsonException("The transfers are empty.");
    }

    public async Task<NodeRealReceipt> GetReceipt(NodeRealChain chain, string hash, CancellationToken token)
    {
        return await this.Call<NodeRealReceipt>(chain, "eth_getTransactionReceipt", [hash], token) ?? throw new JsonException("The receipt is empty.");
    }

    public async Task<string> GetBalance(NodeRealChain chain, string address, CancellationToken token)
    {
        return await this.Call<string>(chain, "eth_getBalance", [address, Latest], token) ?? throw new JsonException("The balance is empty.");
    }

    public async Task<string> GetTokenBalance(NodeRealChain chain, string contract, string address, CancellationToken token)
    {
        var owner = address[2..]
            .ToLowerInvariant()
            .PadLeft(64, '0');
        var call = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["to"] = contract,
            ["data"] = BalanceOf + owner,
        };

        return await this.Call<string>(chain, "eth_call", [call, Latest], token) ?? throw new JsonException("The balance is empty.");
    }

    public async Task<bool> CheckKey(string key, CancellationToken token)
    {
        using var response = await this.Send(NodeRealChain.BnbSmartChain, key, "eth_blockNumber", [], token);

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            return false;

        response.EnsureSuccessStatusCode();

        var answer = await response.Content.ReadFromJsonAsync<JsonRpcResponse<string>>(SourceJson.Options, token) ?? throw new JsonException("The answer is empty.");

        // An error of a call that needs no parameters is the node's, such as its rate limit, not the key's; so is no block.
        return answer.Error is null && !string.IsNullOrEmpty(answer.Result) ? true : throw new HttpRequestException("The node answered no block.");
    }

    private async Task<HttpResponseMessage> Send(NodeRealChain chain, string key, string method, object[] parameters, CancellationToken token)
    {
        return await http.PostAsJsonAsync(new Uri(chain.Node, "v1/" + Uri.EscapeDataString(key)), new { jsonrpc = "2.0", id = 1, method, @params = parameters }, token);
    }

    private async Task<T?> Call<T>(NodeRealChain chain, string method, object[] parameters, CancellationToken token)
    {
        this.savedKey ??= (await keys.FindSourceSecret(KeySource.NodeReal, token))?.ApiKey ?? throw new InvalidOperationException("The NodeReal key is not set.");

        using var response = await this.Send(chain, this.savedKey, method, parameters, token);

        response.EnsureSuccessStatusCode();

        var answer = await response.Content.ReadFromJsonAsync<JsonRpcResponse<T>>(SourceJson.Options, token) ?? throw new JsonException("The answer is empty.");

        return answer.Error is null ? answer.Result : throw new HttpRequestException("The node refused the call.");
    }
}
