using System.Text.Json;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Csu;

namespace EvilBrains.EvilStock.Business.Prices.Csu;

internal sealed class CsuClient(HttpClient http) : ICsuClient
{
    public async Task<IReadOnlyList<DayClose>> GetInflation(CancellationToken token)
    {
        var dataset = await http.GetFromJsonAsync<CsuDataset>(new Uri("api/dotaz/v1/data/vybery/CEN0101HT02?format=JSON_STAT", UriKind.Relative), SourceJson.Options, token);

        return CsuInflation.Read(dataset ?? throw new JsonException("The answer is empty."));
    }
}
