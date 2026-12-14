using EvilBrains.EvilStock.Api.Contract.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets;

public interface IWalletDownloadService
{
    /// <summary>
    /// Reads the new transactions of every Trezor account from its addresses, unless another instance is downloading
    /// or, for a scheduled run, the last download started less than an interval ago.
    /// </summary>
    public Task DownloadWallets(WalletDownloadTrigger trigger, CancellationToken token);

    /// <summary>
    /// Asks the background download of this instance to run now.
    /// </summary>
    public Task<WalletDownloadRequestOutcome> RequestWalletDownload(CancellationToken token);

    public Task<WalletDownloadStateItem> GetWalletDownloadState(CancellationToken token);
}
