using EvilBrains.EvilStock.Data.Entities;

namespace EvilBrains.EvilStock.Business.Crypto;

internal interface ICryptoTransferPairing
{
    /// <summary>
    /// Pairs the unpaired transfers the user did not confirm; answers the pairs made.
    /// </summary>
    public Task<int> Pair(CancellationToken token);

    /// <summary>
    /// The transfers of the coin accounts without their other side.
    /// </summary>
    public IQueryable<Transaction> Unpaired();
}
