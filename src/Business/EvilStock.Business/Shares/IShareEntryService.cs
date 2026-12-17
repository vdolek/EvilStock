using EvilBrains.EvilStock.Api.Contract.Shares;

namespace EvilBrains.EvilStock.Business.Shares;

/// <summary>
/// The employee shares the user enters by hand into an employee shares account.
/// </summary>
public interface IShareEntryService
{
    public Task<ShareEntriesResult> ListShareEntries(Guid accountId, CancellationToken token);

    public Task<ShareEntryResult> AddVesting(Guid accountId, ShareVestingCreate request, CancellationToken token);

    /// <summary>
    /// Books the sale and the withdrawal of its proceeds less the fee.
    /// </summary>
    public Task<ShareEntryResult> AddSale(Guid accountId, ShareSaleCreate request, CancellationToken token);

    /// <summary>
    /// Deletes a vesting, or a sale with its fee and withdrawal; <see langword="null"/> when deleted.
    /// </summary>
    public Task<ShareEntryRefusal?> DeleteShareEntry(Guid accountId, Guid entryId, CancellationToken token);
}
