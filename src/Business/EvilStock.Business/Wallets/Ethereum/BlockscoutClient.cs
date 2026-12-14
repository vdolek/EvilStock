using System.Diagnostics;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Wallets.Ethereum;

namespace EvilBrains.EvilStock.Business.Wallets.Ethereum;

/// <summary>
/// The next page is asked for with the scalar parameters the last one named, on the fixed host and path.
/// </summary>
internal sealed class BlockscoutClient(HttpClient http) : IBlockscoutClient
{
    private const int MaxParameterLength = 200;

    private const int MaxParameters = 10;

    public async Task<BlockscoutAddress> GetAddress(string address, CancellationToken token)
    {
        return await http.GetFromJsonAsync<BlockscoutAddress>(Path(address, ""), SourceJson.Options, token) ?? throw new JsonException("The address is empty.");
    }

    public async Task<BlockscoutPage<T>> GetPage<T>(string address, BlockscoutList list, IReadOnlyDictionary<string, JsonElement>? next, CancellationToken token)
    {
        if (next?.Count > MaxParameters)
            throw new FormatException("The next page has too many parameters.");

        var query = new StringBuilder(list == BlockscoutList.TokenTransfers ? "?type=ERC-20" : "");

        foreach (var (name, value) in next ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal))
        {
            var text = value.ValueKind switch
            {
                JsonValueKind.String => value.GetString()!,
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.GetRawText(),
                JsonValueKind.Null => "",
                JsonValueKind.Undefined or JsonValueKind.Object or JsonValueKind.Array => throw new FormatException("A parameter of the next page is not a scalar."),
                _ => throw new FormatException("A parameter of the next page is not a scalar."),
            };

            if (name.Length > MaxParameterLength || text.Length > MaxParameterLength)
                throw new FormatException("A parameter of the next page is too long.");

            query.Append(query.Length == 0 ? '?' : '&').Append(Uri.EscapeDataString(name)).Append('=').Append(Uri.EscapeDataString(text));
        }

        var path = list switch
        {
            BlockscoutList.Transactions => "/transactions",
            BlockscoutList.InternalTransactions => "/internal-transactions",
            BlockscoutList.TokenTransfers => "/token-transfers",
            _ => throw new UnreachableException(),
        };

        return await http.GetFromJsonAsync<BlockscoutPage<T>>(Path(address, path + query), SourceJson.Options, token) ?? throw new JsonException("The page is empty.");
    }

    public async Task<List<BlockscoutTokenBalance>> ListTokenBalances(string address, CancellationToken token)
    {
        return await http.GetFromJsonAsync<List<BlockscoutTokenBalance>>(Path(address, "/token-balances"), SourceJson.Options, token) ?? throw new JsonException("The balances are empty.");
    }

    private static Uri Path(string address, string rest)
    {
        return new Uri("api/v2/addresses/" + Uri.EscapeDataString(address) + rest, UriKind.Relative);
    }
}
