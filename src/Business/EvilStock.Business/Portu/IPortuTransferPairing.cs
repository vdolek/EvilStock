using EvilBrains.EvilStock.Data.Entities;

namespace EvilBrains.EvilStock.Business.Portu;

internal interface IPortuTransferPairing
{
    /// <summary>
    /// Pairs the transfers of every Portu account the user did not confirm; answers the pairs made.
    /// </summary>
    public Task<int> Pair(CancellationToken token);

    public IQueryable<Transaction> Unpaired();
}
