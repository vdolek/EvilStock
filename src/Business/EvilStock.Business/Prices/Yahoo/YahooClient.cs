using System.Text.Json;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Yahoo;
using EvilBrains.EvilStock.Domain.Stocks;

namespace EvilBrains.EvilStock.Business.Prices.Yahoo;

internal sealed class YahooClient(HttpClient http, TimeProvider clock) : IYahooClient
{
    public async Task<PriceChart> GetChart(string symbol, DateOnly from, CancellationToken token)
    {
        var start = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        var end = clock
            .GetUtcNow()
            .ToUnixTimeSeconds();
        var path = string.Create(CultureInfo.InvariantCulture, $"v8/finance/chart/{Uri.EscapeDataString(symbol)}?period1={start}&period2={end}&interval=1d&events=split");

        var response = await http.GetFromJsonAsync<YahooChartResponse>(new Uri(path, UriKind.Relative), SourceJson.Options, token);

        return YahooChart.Read(response ?? throw new JsonException("The answer is empty."));
    }

    public async Task<List<string>> SearchIsin(string isin, CancellationToken token)
    {
        var path = $"v1/finance/search?q={Uri.EscapeDataString(isin)}&quotesCount=10&newsCount=0";

        var response = await http.GetFromJsonAsync<YahooSearchResponse>(new Uri(path, UriKind.Relative), SourceJson.Options, token);

        return (response ?? throw new JsonException("The answer is empty.")).Quotes.Select(static quote => quote.Symbol).ToList();
    }

    public async Task<List<StockOffer>> SearchStocks(string query, CancellationToken token)
    {
        var path = $"v1/finance/search?q={Uri.EscapeDataString(query)}&quotesCount=20&newsCount=0";

        var response = await http.GetFromJsonAsync<YahooSearchResponse>(new Uri(path, UriKind.Relative), SourceJson.Options, token);

        return StockOffers.Read(response ?? throw new JsonException("The answer is empty."));
    }
}
