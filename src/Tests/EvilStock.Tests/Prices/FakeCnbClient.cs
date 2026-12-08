using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

internal sealed class FakeCnbClient : ICnbClient
{
    public List<CnbRate> Rates { get; } = [];

    public List<int> Years { get; } = [];

    /// <summary>
    /// Thrown by every request where set.
    /// </summary>
    public Exception? Failure { get; set; }

    public Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token)
    {
        this.Years.Add(year);

        if (this.Failure is not null)
            return Task.FromException<IReadOnlyList<CnbRate>>(this.Failure);

        return Task.FromResult<IReadOnlyList<CnbRate>>([.. this.Rates.Where(rate => rate.Day.Year == year)]);
    }
}
