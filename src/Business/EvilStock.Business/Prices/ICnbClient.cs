using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices;

public interface ICnbClient
{
    public Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token);
}
