using System.Text.Json;
using EvilBrains.EvilStock.Domain.Wallets.Ethereum;

namespace EvilBrains.EvilStock.Business.Wallets.Ethereum;

internal interface IBlockscoutClient
{
    public Task<BlockscoutAddress> GetAddress(string address, CancellationToken token);

    /// <summary>
    /// A page of one of the address's lists, newest first: the first without <paramref name="next"/>, else the page it
    /// names.
    /// </summary>
    public Task<BlockscoutPage<T>> GetPage<T>(string address, BlockscoutList list, IReadOnlyDictionary<string, JsonElement>? next, CancellationToken token);

    public Task<List<BlockscoutTokenBalance>> ListTokenBalances(string address, CancellationToken token);
}
