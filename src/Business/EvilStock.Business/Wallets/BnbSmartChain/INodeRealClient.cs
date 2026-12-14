namespace EvilBrains.EvilStock.Business.Wallets.BnbSmartChain;

internal interface INodeRealClient
{
    /// <summary>
    /// A page of the transactions, calls and token transfers of the address in one direction, newest first: the first
    /// without <paramref name="pageKey"/>, else the page it names.
    /// </summary>
    public Task<NodeRealPage> ListTransfers(string address, NodeRealDirection direction, string? pageKey, CancellationToken token);

    /// <summary>
    /// The balance of the address in wei, in hexadecimal.
    /// </summary>
    public Task<string> GetBalance(string address, CancellationToken token);

    /// <summary>
    /// The balance of the address in the token's smallest unit, in hexadecimal.
    /// </summary>
    public Task<string> GetTokenBalance(string contract, string address, CancellationToken token);
}
