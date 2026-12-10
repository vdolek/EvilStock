using System.Net;
using EvilBrains.EvilStock.Business.Prices.Binance;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices.Binance;

/// <summary>
/// Answers the closes set for a symbol; any other symbol is unknown, as Binance answers it.
/// </summary>
internal sealed class FakeBinanceClient : IBinanceClient
{
    public Dictionary<string, List<DayClose>> Closes { get; } = [];

    public Dictionary<string, Exception> Failures { get; } = [];

    public List<string> Requests { get; } = [];

    public async Task<List<DayClose>> ListCloses(string symbol, DateOnly from, CancellationToken token)
    {
        this.Requests.Add(symbol);

        await Task.CompletedTask;

        if (this.Failures.TryGetValue(symbol, out var failure))
            throw failure;

        return this.Closes.TryGetValue(symbol, out var closes) ? closes : throw new HttpRequestException("Bad Request", inner: null, HttpStatusCode.BadRequest);
    }
}
