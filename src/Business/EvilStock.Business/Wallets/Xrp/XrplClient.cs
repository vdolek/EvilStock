using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;

namespace EvilBrains.EvilStock.Business.Wallets.Xrp;

/// <summary>
/// Calls the JSON-RPC methods of an XRP Ledger server in API version 1; every read is of validated ledgers.
/// </summary>
internal sealed class XrplClient(HttpClient http) : IXrplClient
{
    private const int PageSize = 200;

    public async Task<XrplAccountTransactions> ListTransactions(string address, long? fromLedger, JsonElement? marker, CancellationToken token)
    {
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["account"] = address,
            ["ledger_index_min"] = fromLedger ?? -1,
            ["ledger_index_max"] = -1,
            ["limit"] = PageSize,
            ["api_version"] = 1,
        };

        if (marker is { } next)
            parameters["marker"] = next;

        return await this.Call<XrplAccountTransactions>("account_tx", parameters, token);
    }

    public async Task<XrplAccountInfo> GetAccount(string address, CancellationToken token)
    {
        var parameters = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["account"] = address,
            ["ledger_index"] = "validated",
            ["api_version"] = 1,
        };

        return await this.Call<XrplAccountInfo>("account_info", parameters, token);
    }

    private async Task<T> Call<T>(string method, Dictionary<string, object> parameters, CancellationToken token)
    {
        using var response = await http.PostAsJsonAsync("", new { method, @params = (object[])[parameters] }, token);

        response.EnsureSuccessStatusCode();

        var answer = await response.Content.ReadFromJsonAsync<XrplResponse<T>>(SourceJson.Options, token) ?? throw new JsonException("The answer is empty.");

        return answer.Result;
    }
}
