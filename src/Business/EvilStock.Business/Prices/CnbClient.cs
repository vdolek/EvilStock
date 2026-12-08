using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Prices;

internal sealed class CnbClient(HttpClient http) : ICnbClient
{
    public async Task<IReadOnlyList<CnbRate>> GetYearRates(int year, CancellationToken token)
    {
        var json = await http.GetStringAsync(new Uri(string.Create(CultureInfo.InvariantCulture, $"cnbapi/exrates/daily-year?year={year}&lang=EN"), UriKind.Relative), token);

        return CnbRates.Parse(json);
    }
}
