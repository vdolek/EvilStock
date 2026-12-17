namespace EvilBrains.EvilStock.Business.Stocks;

/// <summary>
/// The stocks of employee shares accounts, found and verified at Yahoo Finance.
/// </summary>
public interface IStockService
{
    public Task<StockOffersResult> SearchStocks(string query, CancellationToken token);

    public Task<StockResult> GetStock(string symbol, CancellationToken token);

    /// <summary>
    /// The verified stock's asset: the one the evidence already prices by the symbol, or a new one added to the
    /// context unsaved.
    /// </summary>
    public Task<ShareAssetResult> ResolveShareAsset(string symbol, CancellationToken token);
}
