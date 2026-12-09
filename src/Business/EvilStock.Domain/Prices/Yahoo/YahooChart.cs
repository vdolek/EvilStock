namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

public static class YahooChart
{
    private const decimal MaxClose = 1_000_000_000_000m;

    /// <summary>
    /// A bar's day is its timestamp in the exchange's time zone, or at its current offset where the zone is unknown;
    /// a day keeps its last bar. The close is unadjusted for dividends and rounded to six places; a bar without a close
    /// is left out. Throws a <see cref="FormatException"/> on a close that is no price or a currency that is no code.
    /// </summary>
    public static PriceChart Read(YahooChartResponse response)
    {
        var result = response.Chart.Result[0];
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(result.Meta.ExchangeTimezoneName ?? "", out var found)
            ? found
            : TimeZoneInfo.CreateCustomTimeZone("exchange", TimeSpan.FromSeconds(result.Meta.GmtOffset ?? throw new FormatException("The answer has neither a zone nor an offset.")), "exchange", "exchange");
        var closes = new Dictionary<DateOnly, decimal>();
        var timestamps = result.Timestamp ?? [];
        var values = result.Indicators.Quote[0].Close ?? [];

        for (var index = 0; index < timestamps.Count; index++)
        {
            if (values[index] is not { } close)
                continue;

            var value = Math.Round(close, 6, MidpointRounding.AwayFromZero);

            if (value is <= 0 or >= MaxClose)
                throw new FormatException("A close is not a price.");

            closes[Day(timestamps[index], zone)] = value;
        }

        DateOnly? splitDay = result.Events?.Splits is { Count: > 0 } splits
            ? splits.Values.Max(split => Day(split.Date, zone))
            : null;

        if (result.Meta.Currency is not { Length: > 0 and <= 8 })
            throw new FormatException("The currency is not a currency code.");

        return new PriceChart(result.Meta.Currency, [.. closes.Select(static close => new DayClose(close.Key, close.Value))], splitDay);
    }

    private static DateOnly Day(long timestamp, TimeZoneInfo zone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(timestamp), zone).DateTime);
    }
}
