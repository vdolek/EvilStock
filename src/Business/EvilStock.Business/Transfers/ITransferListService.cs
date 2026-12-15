using EvilBrains.EvilStock.Api.Contract.Transfers;

namespace EvilBrains.EvilStock.Business.Transfers;

/// <summary>
/// The transfers of every portfolio in three lists, each paged newest first.
/// </summary>
public interface ITransferListService
{
    /// <summary>
    /// The transfers without their other side the user has not decided about, with the arrivals a coin transfer out
    /// may be exchanged for.
    /// </summary>
    public Task<OpenTransferPageItem> ListUnpairedTransfers(int page, int pageSize, CancellationToken token);

    /// <summary>
    /// The transfers the user confirmed or paired as an exchange; an exchange once, by its transfer out.
    /// </summary>
    public Task<ConfirmedTransferPageItem> ListConfirmedTransfers(int page, int pageSize, CancellationToken token);

    /// <summary>
    /// The transfers in the application paired with their transfer out, AnyCoin purchases included.
    /// </summary>
    public Task<PairedTransferPageItem> ListPairedTransfers(int page, int pageSize, CancellationToken token);
}
