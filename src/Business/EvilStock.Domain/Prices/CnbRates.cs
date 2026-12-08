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

        var rates = document.RootElement
            .GetProperty("rates")
            .EnumerateArray();

        return [.. rates.Select(Rate)];
    }

    private static CnbRate Rate(JsonElement rate)
    {
        var code = rate
            .GetProperty("currencyCode")
            .GetString();
        var validFor = rate
            .GetProperty("validFor")
            .GetString();
        var amount = rate
            .GetProperty("amount")
            .GetDecimal();
        var czk = rate
            .GetProperty("rate")
            .GetDecimal();

        if (code is not { Length: > 0 and <= 8 } || amount <= 0 || czk <= 0)
            throw new FormatException("A rate has no currency code, or no positive amount or rate.");

        return new CnbRate(code, DateOnly.ParseExact(validFor ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture), czk / amount);
    }
}
