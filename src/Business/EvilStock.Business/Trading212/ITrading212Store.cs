using EvilBrains.EvilStock.Data.Entities;

namespace EvilBrains.EvilStock.Business.Trading212;

internal interface ITrading212Store
{
    public Task<Account?> FindAccount(string name, CancellationToken token);

    /// <summary>
    /// The keys of the items stored, and of those remembered as not stored.
    /// </summary>
    public Task<HashSet<string>> ListDedupeKeys(Guid accountId, CancellationToken token);

    /// <summary>
    /// Reads the instruments the source lists where saving the read will need them, so that the read happens outside
    /// the database transaction of <see cref="Save"/>; a failure is thrown where the list is needed.
    /// </summary>
    public Task ReadInstruments(Trading212Read read, CancellationToken token);

    /// <summary>
    /// Reads the CNB rates where a fractional deposit of the read has to be compared with the withheld tax, outside the
    /// transaction of <see cref="Save"/>; without them the deposit corrects the tax.
    /// </summary>
    public Task ReadRates(Account? account, Trading212Read read, CancellationToken token);

    public Task<Trading212Saved> Save(Account? account, Trading212Read read, DateTime started, List<string> warnings, CancellationToken token);
}
