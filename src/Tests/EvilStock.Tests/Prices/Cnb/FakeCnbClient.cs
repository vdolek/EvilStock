using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;

namespace EvilBrains.EvilStock.Tests.Prices.Cnb;

internal sealed class FakeCnbClient : ICnbClient
{
    public List<CnbRate> Rates { get; } = [];

    public List<int> Years { get; } = [];

    public List<DayClose> RepoRates { get; } = [];

    /// <summary>
    /// Thrown by the request of the repo rates where set.
    /// </summary>
    public Exception? RepoFailure { get; set; }

    /// <summary>
    /// Thrown by every request where set.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    /// Years whose request fails.
    /// </summary>
    public HashSet<int> FailingYears { get; } = [];

    public Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token)
    {
        this.Years.Add(year);

        if (this.Failure is not null)
            return Task.FromException<IReadOnlyList<CnbRate>>(this.Failure);

        if (this.FailingYears.Contains(year))
            return Task.FromException<IReadOnlyList<CnbRate>>(new HttpRequestException("The year failed."));

        return Task.FromResult<IReadOnlyList<CnbRate>>(this.Rates.Where(rate => rate.Day.Year == year).ToArray());
    }

    public async Task<IReadOnlyList<DayClose>> GetRepoRates(CancellationToken token)
    {
        await Task.CompletedTask;

        return this.RepoFailure is null ? [.. this.RepoRates] : throw this.RepoFailure;
    }
}
