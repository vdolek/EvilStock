using EvilBrains.EvilStock.Domain.Prices.Cnb;

namespace EvilBrains.EvilStock.Business.Prices.Cnb;

public interface ICnbClient
{
    public Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token);
}
