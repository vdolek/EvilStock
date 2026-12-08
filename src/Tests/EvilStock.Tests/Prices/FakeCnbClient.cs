using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

internal sealed class FakeCnbClient : ICnbClient
{
    public List<CnbRate> Rates { get; } = [];

    public List<int> Years { get; } = [];

    public Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token)
    {
        this.Years.Add(year);

        return Task.FromResult<IReadOnlyList<CnbRate>>([.. this.Rates.Where(rate => rate.Day.Year == year)]);
    }
}
