using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices.Yahoo;

/// <summary>
/// Answers the chart set for a symbol; any other symbol is not found.
/// </summary>
internal sealed class FakeYahooClient : IYahooClient
{
    public Dictionary<string, PriceChart> Charts { get; } = [];

    public List<(string Symbol, DateOnly From)> Requests { get; } = [];

    public async Task<PriceChart> GetChart(string symbol, DateOnly from, CancellationToken token)
    {
        this.Requests.Add((symbol, from));

        await Task.CompletedTask;

        return this.Charts.TryGetValue(symbol, out var chart) ? chart : throw new HttpRequestException("Not Found");
    }
}
