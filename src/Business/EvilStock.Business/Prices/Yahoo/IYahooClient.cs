using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices.Yahoo;

public interface IYahooClient
{
    /// <summary>
    /// The daily closes of <paramref name="symbol"/> from <paramref name="from"/> to now.
    /// </summary>
    public Task<PriceChart> GetChart(string symbol, DateOnly from, CancellationToken token);

    /// <summary>
    /// The symbols Yahoo offers for <paramref name="isin"/>.
    /// </summary>
    public Task<List<string>> SearchIsin(string isin, CancellationToken token);
}
