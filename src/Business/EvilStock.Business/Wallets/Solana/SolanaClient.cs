using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Wallets.Solana;

namespace EvilBrains.EvilStock.Business.Wallets.Solana;

/// <summary>
/// Calls the JSON-RPC methods of a Solana node; every read is of finalized data.
/// </summary>
internal sealed class SolanaClient(HttpClient http) : ISolanaClient
{
    public const int PageSize = 1_000;

    private const string Finalized = "finalized";

    public async Task<List<SolanaSignature>> ListSignatures(string address, string? before, string? until, CancellationToken token)
    {
        var options = new Dictionary<string, object>(StringComparer.Ordinal) { ["limit"] = PageSize, ["commitment"] = Finalized };

        if (before is not null)
            options["before"] = before;

        if (until is not null)
            options["until"] = until;

        return await this.Call<List<SolanaSignature>>("getSignaturesForAddress", [address, options], token) ?? throw new JsonException("The signatures are empty.");
    }

    public async Task<SolanaTransaction?> GetTransaction(string signature, CancellationToken token)
    {
        var options = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["encoding"] = "jsonParsed",
            ["maxSupportedTransactionVersion"] = 0,
            ["commitment"] = Finalized,
        };

        return await this.Call<SolanaTransaction>("getTransaction", [signature, options], token);
    }

    public async Task<long> GetBalance(string address, CancellationToken token)
    {
        var options = new Dictionary<string, object>(StringComparer.Ordinal) { ["commitment"] = Finalized };

        return (await this.Call<SolanaBalance>("getBalance", [address, options], token) ?? throw new JsonException("The balance is empty.")).Value;
    }

    private async Task<T?> Call<T>(string method, object[] parameters, CancellationToken token)
    {
        using var response = await http.PostAsJsonAsync("", new { jsonrpc = "2.0", id = 1, method, @params = parameters }, token);

        response.EnsureSuccessStatusCode();

        var answer = await response.Content.ReadFromJsonAsync<JsonRpcResponse<T>>(SourceJson.Options, token) ?? throw new JsonException("The answer is empty.");

        return answer.Error is null ? answer.Result : throw new HttpRequestException("The node refused the call.");
    }
}
