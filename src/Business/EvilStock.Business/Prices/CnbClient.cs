using System.Net.Http.Json;
using System.Text.Json;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices;

internal sealed class CnbClient(HttpClient http) : ICnbClient
{
    public async Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token)
    {
        var response = await http.GetFromJsonAsync<CnbRatesResponse>(new Uri(string.Create(CultureInfo.InvariantCulture, $"cnbapi/exrates/daily-year?year={year}&lang=EN"), UriKind.Relative), SourceJson.Options, token);

        return CnbRates.Read(response ?? throw new JsonException("The answer is empty."));
    }
}
