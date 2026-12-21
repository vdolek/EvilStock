using EvilBrains.EvilStock.Domain.AnyCoin;

namespace EvilBrains.EvilStock.Business.AnyCoin;

internal interface IAnyCoinPurchasePairing
{
    /// <summary>
    /// Removes the deposits and payments of purchases whose arrival is gone, so they wait again.
    /// </summary>
    public Task RemoveWithoutArrival(CancellationToken token);

    /// <summary>
    /// Pairs the waiting purchases of a Trezor account, or of every one, with the unpaired arrivals of its coins.
    /// </summary>
    public Task<AnyCoinPairs> Pair(Guid? accountId, CancellationToken token);

    /// <summary>
    /// The purchases of the uploads not taken back that have no transaction, of an account or of every one, by account
    /// and stored row. A row the import no longer understands waits for nothing.
    /// </summary>
    public Task<Dictionary<Guid, Dictionary<Guid, WaitingPurchase>>> ListWaiting(Guid? accountId, CancellationToken token);
}
