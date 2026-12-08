using System.Text.Json;

namespace EvilBrains.EvilStock.Domain.Prices;

/// <summary>
/// The answer of <c>query1.finance.yahoo.com/v8/finance/chart</c> at a daily interval.
/// </summary>
public static class YahooChart
{
    /// <summary>
    /// A bar's day is its timestamp in the exchange's time zone, or at its current offset where the zone is unknown;
    /// a day keeps its last bar. The close is unadjusted for dividends and rounded to six places; a bar without a close
    /// is left out. Throws on an answer of another shape.
    /// </summary>
    public static PriceChart Parse(string json)
    {
        using var document = JsonDocument.Parse(json);

        var result = document.RootElement
            .GetProperty("chart")
            .GetProperty("result")[0];
        var meta = result.GetProperty("meta");
        var zone = meta.TryGetProperty("exchangeTimezoneName", out var zoneName) && TimeZoneInfo.TryFindSystemTimeZoneById(zoneName.GetString() ?? "", out var found)
            ? found
            : TimeZoneInfo.CreateCustomTimeZone("exchange", TimeSpan.FromSeconds(meta.GetProperty("gmtoffset").GetInt64()), "exchange", "exchange");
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

                var moment = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(timestamps[index].GetInt64()), zone);

                closes[DateOnly.FromDateTime(moment.DateTime)] = Math.Round(close.GetDecimal(), 6, MidpointRounding.AwayFromZero);
            }
        }

        DateOnly? splitDay = null;

        if (result.TryGetProperty("events", out var events) && events.TryGetProperty("splits", out var splits))
        {
            splitDay = splits
                .EnumerateObject()
                .Max(split => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(split.Value.GetProperty("date").GetInt64()), zone).DateTime));
        }

        var currency = meta
            .GetProperty("currency")
            .GetString();

        return new PriceChart(currency ?? "", [.. closes.Select(static close => new DayClose(close.Key, close.Value))], splitDay);
    }
}
