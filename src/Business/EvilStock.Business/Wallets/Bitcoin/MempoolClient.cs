using System.Text.Json;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

internal sealed class MempoolClient(HttpClient http) : IMempoolClient
{
    public async Task<MempoolAddress> GetAddress(string address, CancellationToken token)
    {
        return await http.GetFromJsonAsync<MempoolAddress>(Path(address, ""), SourceJson.Options, token) ?? throw new JsonException("The address is empty.");
    }

    public async Task<List<MempoolTransaction>> ListTransactions(string address, string? afterTxid, CancellationToken token)
    {
        var path = Path(address, afterTxid is null ? "/txs/chain" : "/txs/chain/" + Uri.EscapeDataString(afterTxid));

        return await http.GetFromJsonAsync<List<MempoolTransaction>>(path, SourceJson.Options, token) ?? throw new JsonException("The page is empty.");
    }

    private static Uri Path(string address, string rest)
    {
        return new Uri("api/address/" + Uri.EscapeDataString(address) + rest, UriKind.Relative);
    }
}
