using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Business.Trezor;

internal interface ITrezorLedger
{
    public Task<HashSet<string>> ListDedupeKeys(Guid accountId, CancellationToken token);

    /// <summary>
    /// The portfolio of each coin, created with its first transaction.
    /// </summary>
    public Task<ResolvedNames> ResolvePortfolios(Guid accountId, IEnumerable<string> coins, CancellationToken token);

    /// <summary>
    /// Every coin booked has a Yahoo symbol and is priced in US dollars.
    /// </summary>
    public Task<ResolvedNames> ResolveAssets(IEnumerable<string> coins, CancellationToken token);

    /// <summary>
    /// The change of each holding of the account on each day.
    /// </summary>
    public Task<List<HoldingChange>> ListHoldingChanges(Guid accountId, CancellationToken token);
}
