using System.Net;
using System.Text.Json;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Binance;

namespace EvilBrains.EvilStock.Business.Prices.Binance;

internal sealed class BinanceClient(HttpClient http, BinanceLimit limit, TimeProvider clock) : IBinanceClient
{
    private const int PageSize = 1000;

    // A ban for too many requests; a limit answers 429.
    private const HttpStatusCode Banned = (HttpStatusCode)418;

    private static readonly TimeSpan DefaultWait = TimeSpan.FromMinutes(1);

    public async Task<List<DayClose>> ListCloses(string symbol, DateOnly from, CancellationToken token)
    {
        var closes = new List<DayClose>();

        for (var start = from; ;)
        {
            var page = await this.GetPage(symbol, start, token);

            closes.AddRange(BinanceKlines.Read(page));

            if (page.Count < PageSize)
                return closes;

            start = closes[^1].Day.AddDays(1);
        }
    }

    private async Task<List<List<JsonElement>>> GetPage(string symbol, DateOnly start, CancellationToken token)
    {
        if (clock.GetUtcNow() < limit.BlockedUntil)
            throw new HttpRequestException("Binance asked to wait.", inner: null, HttpStatusCode.TooManyRequests);

        var startTime = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds();
        var path = string.Create(CultureInfo.InvariantCulture, $"api/v3/klines?symbol={Uri.EscapeDataString(symbol)}&interval=1d&startTime={startTime}&limit={PageSize}");

        using var response = await http.GetAsync(new Uri(path, UriKind.Relative), token);

        if (response.StatusCode is HttpStatusCode.TooManyRequests or Banned)
        {
            var retryAfter = response.Headers.RetryAfter;
            var wait = retryAfter?.Delta ?? (retryAfter?.Date - clock.GetUtcNow()) ?? DefaultWait;

            limit.BlockedUntil = clock.GetUtcNow() + wait;

            throw new HttpRequestException("Binance limited the requests.", inner: null, HttpStatusCode.TooManyRequests);
        }

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<List<JsonElement>>>(SourceJson.Options, token)
            ?? throw new JsonException("The answer is empty.");
    }
}
