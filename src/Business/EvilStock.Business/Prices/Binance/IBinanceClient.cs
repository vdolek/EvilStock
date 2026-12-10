using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices.Binance;

public interface IBinanceClient
{
    /// <summary>
    /// The daily closes of <paramref name="symbol"/> from <paramref name="from"/> to today. Throws an
    /// <see cref="HttpRequestException"/> with the status 429 on a limit, also without asking while Binance asked to wait.
    /// </summary>
    public Task<List<DayClose>> ListCloses(string symbol, DateOnly from, CancellationToken token);
}
