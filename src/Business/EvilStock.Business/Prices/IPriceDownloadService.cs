using EvilBrains.EvilStock.Api.Contract.Prices;

namespace EvilBrains.EvilStock.Business.Prices;

public interface IPriceDownloadService
{
    /// <summary>
    /// Downloads the rates and prices of every asset with an entry and of their quote assets, unless another
    /// instance is downloading or, for a scheduled run, the last download started less than an interval ago and no
    /// import added transactions since.
    /// </summary>
    public Task<PriceDownloadItem> DownloadPrices(PriceDownloadTrigger trigger, CancellationToken token);

    /// <summary>
    /// The last run and the asset count of each source, and when the next scheduled download is due.
    /// </summary>
    public Task<PriceDownloadStateItem> GetPriceDownloadState(CancellationToken token);
}
