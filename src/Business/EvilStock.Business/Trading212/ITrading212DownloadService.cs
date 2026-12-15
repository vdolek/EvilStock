using EvilBrains.EvilStock.Api.Contract.Trading212;

namespace EvilBrains.EvilStock.Business.Trading212;

public interface ITrading212DownloadService
{
    /// <summary>
    /// Downloads what the account added since the last download, unless the key is missing, another instance is
    /// downloading or, for a scheduled run, the last download started less than an interval ago.
    /// </summary>
    public Task DownloadTrading212(Trading212DownloadTrigger trigger, CancellationToken token);

    /// <summary>
    /// Asks the background download of this instance to run now.
    /// </summary>
    public Task<Trading212DownloadRequestOutcome> RequestTrading212Download(CancellationToken token);

    public Task<Trading212DownloadStateItem> GetTrading212DownloadState(CancellationToken token);
}
