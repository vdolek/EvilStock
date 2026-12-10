using System.Text.Json;

namespace EvilBrains.EvilStock.Domain.Prices.Binance;

public static class BinanceKlines
{
    private const decimal MaxClose = 1_000_000_000_000m;

    /// <summary>
    /// A candle's day is its opening in UTC and its close the price that ends the day; today's open candle gives today's
    /// price. Throws a <see cref="FormatException"/> on a candle without an opening time or a close that is no price.
    /// </summary>
    public static List<DayClose> Read(IReadOnlyList<IReadOnlyList<JsonElement>> klines)
    {
        return [.. klines.Select(Close)];
    }

    private static DayClose Close(IReadOnlyList<JsonElement> kline)
    {
        if (kline.Count < 5 || kline[0].ValueKind != JsonValueKind.Number || !kline[0].TryGetInt64(out var opened))
            throw new FormatException("A candle has no opening time.");

        if (kline[4].ValueKind != JsonValueKind.String
            || !decimal.TryParse(kline[4].GetString(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var close)
            || close is <= 0 or >= MaxClose)
        {
            throw new FormatException("A candle's close is not a price.");
        }

        var day = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeMilliseconds(opened).UtcDateTime);

        return new DayClose(day, close);
    }
}
