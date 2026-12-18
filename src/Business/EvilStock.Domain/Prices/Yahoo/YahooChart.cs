using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices.Yahoo;

public static class YahooChart
{
    private const decimal MaxClose = 1_000_000_000_000m;

    private const decimal MaxRatio = 1_000_000m;

    private const string Cryptocurrency = "CRYPTOCURRENCY";

    // The scale of a stored close.
    private const int MaxPlaces = 18;

    // Yahoo quotes some exchanges in the hundredth of the currency.
    private static readonly Dictionary<string, string> MinorUnits = new(StringComparer.Ordinal) { ["GBp"] = "GBP", ["GBX"] = "GBP", ["ZAc"] = "ZAR", ["ILA"] = "ILS" };

    /// <summary>
    /// A bar's day is its timestamp in the exchange's time zone, or at its current offset where the zone is unknown;
    /// a day keeps its last bar. The close is unadjusted for dividends and for the splits of the range, and rounded to six
    /// places past its leading zeros; a bar without a close is left out. A hundredth of a currency becomes the currency.
    /// The name is the long name, or the short one; a coin's drops the currency it is quoted in.
    /// Throws a <see cref="FormatException"/> on a close that is no price, a split that is no ratio or a currency that is
    /// no code.
    /// </summary>
    public static PriceChart Read(YahooChartResponse response)
    {
        var result = response.Chart.Result[0];
        var zone = TimeZoneInfo.TryFindSystemTimeZoneById(result.Meta.ExchangeTimezoneName ?? "", out var found)
            ? found
            : TimeZoneInfo.CreateCustomTimeZone("exchange", TimeSpan.FromSeconds(result.Meta.GmtOffset ?? throw new FormatException("The answer has neither a zone nor an offset.")), "exchange", "exchange");

        if (result.Meta.Currency is not { Length: > 0 and <= 8 } currency)
            throw new FormatException("The currency is not a currency code.");

        var (code, divisor) = MinorUnits.TryGetValue(currency, out var major) ? (major, 100m) : (currency, 1m);

        var splits = (result.Events?.Splits?.Values ?? [])
            .Select(split => split is { Numerator: > 0 and < MaxRatio, Denominator: > 0 and < MaxRatio }
                ? new StockSplit(Day(split.Date, zone), split.Numerator / split.Denominator)
                : throw new FormatException("A split is not a ratio."))
            .OrderBy(static split => split.Day)
            .ToList();

        var closes = new Dictionary<DateOnly, decimal>();
        var timestamps = result.Timestamp ?? [];
        var values = result.Indicators.Quote[0].Close ?? [];

        for (var index = 0; index < timestamps.Count; index++)
        {
            if (values[index] is not { } close)
                continue;

            var day = Day(timestamps[index], zone);

            // Yahoo divides a close by every later split.
            var ratio = splits
                .Where(split => split.Day > day)
                .Aggregate(1m, static (product, split) => product * split.Ratio);

            // A close below one keeps six places past its leading zeros.
            var unrounded = close * ratio / divisor;
            var places = 6;

            for (var scaled = unrounded; scaled is > 0 and < 0.1m && places < MaxPlaces; scaled *= 10)
                places++;

            var value = Math.Round(unrounded, places, MidpointRounding.AwayFromZero);

            if (value is <= 0 or >= MaxClose)
                throw new FormatException("A close is not a price.");

            closes[day] = value;
        }

        return new PriceChart(
            code,
            closes.Select(static close => new DayClose(close.Key, close.Value)).ToArray(),
            splits,
            Name(result.Meta),
            AssetNames.ParseOrDefault(result.Meta.FullExchangeName),
            result.Meta.InstrumentType);
    }

    private static string? Name(YahooChartMeta meta)
    {
        var name = (string.IsNullOrWhiteSpace(meta.LongName) ? meta.ShortName : meta.LongName)?.Trim();
        var quoted = " " + meta.Currency;

        if (name is not null && string.Equals(meta.InstrumentType, Cryptocurrency, StringComparison.Ordinal) && name.EndsWith(quoted, StringComparison.Ordinal))
            name = name[..^quoted.Length].TrimEnd();

        return AssetNames.ParseOrDefault(name);
    }

    private static DateOnly Day(long timestamp, TimeZoneInfo zone)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(timestamp), zone).DateTime);
    }
}
