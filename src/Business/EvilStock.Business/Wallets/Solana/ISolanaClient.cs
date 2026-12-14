using EvilBrains.EvilStock.Domain.Wallets.Solana;

namespace EvilBrains.EvilStock.Business.Wallets.Solana;

internal interface ISolanaClient
{
    /// <summary>
    /// The finalized transactions of the address, newest first: up to 1,000 older than <paramref name="before"/> and
    /// newer than <paramref name="until"/>.
    /// </summary>
    public Task<List<SolanaSignature>> ListSignatures(string address, string? before, string? until, CancellationToken token);

    /// <summary>
    /// A finalized transaction; none where the node does not know it.
    /// </summary>
    public Task<SolanaTransaction?> GetTransaction(string signature, CancellationToken token);

    public Task<long> GetBalance(string address, CancellationToken token);
}
