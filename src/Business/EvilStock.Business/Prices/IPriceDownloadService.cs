using EvilBrains.EvilStock.Api.Contract.Prices;

namespace EvilBrains.EvilStock.Business.Prices;

public interface IPriceDownloadService
{
    /// <summary>
    /// Downloads the rates and prices of every asset with an entry and of their quote assets, unless another
    /// instance is downloading.
    /// </summary>
    public Task<PriceDownloadItem> DownloadPrices(CancellationToken token);
}
