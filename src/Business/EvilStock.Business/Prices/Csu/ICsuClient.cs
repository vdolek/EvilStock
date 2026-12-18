using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices.Csu;

public interface ICsuClient
{
    /// <summary>
    /// The monthly change of the consumer price index in %, dated the last day of its month.
    /// </summary>
    public Task<IReadOnlyList<DayClose>> GetInflation(CancellationToken token);
}
