using EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

namespace EvilBrains.EvilStock.Business.Wallets.Bitcoin;

internal interface IMempoolClient
{
    public Task<MempoolAddress> GetAddress(string address, CancellationToken token);

    /// <summary>
    /// The address's confirmed transactions, newest first, a page at a time: those older than <paramref name="afterTxid"/>
    /// or, without it, the newest.
    /// </summary>
    public Task<List<MempoolTransaction>> ListTransactions(string address, string? afterTxid, CancellationToken token);
}
