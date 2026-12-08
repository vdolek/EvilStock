using System.Text.Json;

namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The answer of <c>api.cnb.cz/cnbapi/exrates/daily-year</c>.
/// </summary>
public static class CnbRates
{
    /// <summary>
    /// Throws on an answer of another shape.
    /// </summary>
    public static IReadOnlyList<CnbRate> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);

        return
        [
            .. document.RootElement
                .GetProperty("rates")
                .EnumerateArray()
                .Select(static rate => new CnbRate(
                    rate.GetProperty("currencyCode").GetString() ?? throw new InvalidOperationException("A rate has no currency code."),
                    DateOnly.ParseExact(rate.GetProperty("validFor").GetString() ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    rate.GetProperty("rate").GetDecimal() / rate.GetProperty("amount").GetDecimal())),
        ];
    }
}
