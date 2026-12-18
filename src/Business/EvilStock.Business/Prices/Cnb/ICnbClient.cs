using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;

namespace EvilBrains.EvilStock.Business.Prices.Cnb;

public interface ICnbClient
{
    public Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token);

    /// <summary>
    /// The two-week repo rate in % from each day it took effect.
    /// </summary>
    public Task<IReadOnlyList<DayClose>> GetRepoRates(CancellationToken token);
}
