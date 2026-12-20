using EvilBrains.EvilStock.Domain.Wallets.NodeReal;

namespace EvilBrains.EvilStock.Business.Wallets.NodeReal;

internal interface INodeRealClient
{
    /// <summary>
    /// A page of the transfers of the address on the network in one direction, newest first: without <paramref name="contracts"/> the
    /// transactions and calls, else the transfers of those token contracts. The first page without
    /// <paramref name="pageKey"/>, else the page it names.
    /// </summary>
    public Task<NodeRealPage> ListTransfers(NodeRealChain chain, string address, NodeRealDirection direction, IReadOnlyList<string>? contracts, string? pageKey, CancellationToken token);

    /// <summary>
    /// Whether NodeReal accepts the key; throws when it cannot tell.
    /// </summary>
    public Task<bool> CheckKey(string key, CancellationToken token);

    /// <summary>
    /// The receipt of a mined transaction.
    /// </summary>
    public Task<NodeRealReceipt> GetReceipt(NodeRealChain chain, string hash, CancellationToken token);

    /// <summary>
    /// The balance of the address in wei, in hexadecimal.
    /// </summary>
    public Task<string> GetBalance(NodeRealChain chain, string address, CancellationToken token);

    /// <summary>
    /// The balance of the address in the token's smallest unit, in hexadecimal.
    /// </summary>
    public Task<string> GetTokenBalance(NodeRealChain chain, string contract, string address, CancellationToken token);
}
