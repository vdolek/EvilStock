using System.Net;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Stocks;

namespace EvilBrains.EvilStock.Tests.Prices.Yahoo;

/// <summary>
/// Answers the chart set for a symbol and the offers set for an ISIN or a search; any other symbol is not found.
/// </summary>
internal sealed class FakeYahooClient : IYahooClient
{
    public Dictionary<string, PriceChart> Charts { get; } = [];

    public Dictionary<string, List<string>> IsinOffers { get; } = [];

    public Dictionary<string, Exception> Failures { get; } = [];

    public Dictionary<string, List<StockOffer>> StockOffers { get; } = [];

    public List<ChartRequest> Requests { get; } = [];

    public async Task<PriceChart> GetChart(string symbol, DateOnly from, CancellationToken token)
    {
        this.Requests.Add(new ChartRequest(symbol, from));

        await Task.CompletedTask;

        if (this.Failures.TryGetValue(symbol, out var failure))
            throw failure;

        return this.Charts.TryGetValue(symbol, out var chart) ? chart : throw new HttpRequestException("Not Found", inner: null, HttpStatusCode.NotFound);
    }

    public async Task<List<string>> SearchIsin(string isin, CancellationToken token)
    {
        await Task.CompletedTask;

        return this.IsinOffers.GetValueOrDefault(isin, []);
    }

    public async Task<List<StockOffer>> SearchStocks(string query, CancellationToken token)
    {
        await Task.CompletedTask;

        if (this.Failures.TryGetValue(query, out var failure))
            throw failure;

        return this.StockOffers.GetValueOrDefault(query, []);
    }
}
