using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices.Yahoo;

public interface IYahooClient
{
    /// <summary>
    /// The daily closes of <paramref name="symbol"/> from <paramref name="from"/> to now.
    /// </summary>
    public Task<PriceChart> GetChart(string symbol, DateOnly from, CancellationToken token);
}
