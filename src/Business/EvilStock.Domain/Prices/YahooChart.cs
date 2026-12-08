using System.Text.Json;

namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The answer of <c>query1.finance.yahoo.com/v8/finance/chart</c> at a daily interval.
/// </summary>
public static class YahooChart
{
    /// <summary>
    /// A bar's day is its timestamp shifted by the exchange's offset; the close is unadjusted for dividends and
    /// rounded to six places; a bar without a close is left out. Throws on an answer of another shape.
    /// </summary>
    public static PriceChart Parse(string json)
    {
        using var document = JsonDocument.Parse(json);

        var result = document.RootElement
            .GetProperty("chart")
            .GetProperty("result")[0];
        var meta = result.GetProperty("meta");
        var offset = meta.GetProperty("gmtoffset").GetInt64();
        // A day keeps its last bar.
        var closes = new Dictionary<DateOnly, decimal>();

        // A range without trading has no timestamps at all.
        if (result.TryGetProperty("timestamp", out var timestamps))
        {
            var values = result
                .GetProperty("indicators")
                .GetProperty("quote")[0]
                .GetProperty("close");

            for (var index = 0; index < timestamps.GetArrayLength(); index++)
            {
                var close = values[index];

                if (close.ValueKind == JsonValueKind.Null)
                    continue;

                var moment = DateTimeOffset.FromUnixTimeSeconds(timestamps[index].GetInt64() + offset);

                closes[DateOnly.FromDateTime(moment.UtcDateTime)] = Math.Round(close.GetDecimal(), 6, MidpointRounding.AwayFromZero);
            }
        }

        var split = result.TryGetProperty("events", out var events) && events.TryGetProperty("splits", out _);

        return new PriceChart(meta.GetProperty("currency").GetString() ?? "", [.. closes.Select(static close => new DayClose(close.Key, close.Value))], split);
    }
}
