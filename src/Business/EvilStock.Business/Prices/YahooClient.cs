using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices;

internal sealed class YahooClient(HttpClient http, TimeProvider clock) : IYahooClient
{
    public async Task<PriceChart> GetChart(string symbol, DateOnly from, CancellationToken token)
    {
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        var end = clock
            .GetUtcNow()
            .ToUnixTimeSeconds();
        var path = string.Create(CultureInfo.InvariantCulture, $"v8/finance/chart/{Uri.EscapeDataString(symbol)}?period1={start}&period2={end}&interval=1d&events=split");

        var json = await http.GetStringAsync(new Uri(path, UriKind.Relative), token);

        return YahooChart.Parse(json);
    }
}
