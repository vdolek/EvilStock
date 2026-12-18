using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The koruna rates of the currencies for taxes: the daily ČNB rate and the uniform rate of a year, the average of the
/// rates of the last day of each month (§ 38 odst. 7 ZDP).
/// </summary>
public sealed class TaxRates
{
    private const int YearMonths = 12;

    // A month-end rate is the last one published at most this many days before the month's end.
    private const int MonthEndReach = 10;

    private readonly Dictionary<Guid, HistoryPrice[]> rates;

    private readonly HashSet<Guid> koruna;

    private readonly DateOnly today;

    public TaxRates(IReadOnlyList<HistoryAsset> assets, IReadOnlyList<HistoryPrice> prices, DateOnly today)
    {
        List<HistoryAsset> currencies = [.. assets.Where(static asset => asset.Kind == AssetKind.Currency)];

        this.koruna =
        [
            .. currencies
                .Where(static asset => asset.QuoteAssetId is null)
                .Select(static asset => asset.Id),
        ];

        var currencyIds = currencies
            .Select(static asset => asset.Id)
            .ToHashSet();

        this.rates = prices
            .Where(price => currencyIds.Contains(price.AssetId))
            .GroupBy(static price => price.AssetId)
            .ToDictionary(
                static group => group.Key,
                static group => group
                    .OrderBy(static price => price.Day)
                    .ToArray());

        this.today = today;
    }

    /// <summary>
    /// The last rate published on or before the day; none before the first.
    /// </summary>
    public decimal? Daily(Guid currencyId, DateOnly day)
    {
        if (this.koruna.Contains(currencyId))
            return 1;

        return this.Last(currencyId, day, from: DateOnly.MinValue);
    }

    /// <summary>
    /// The average of the month-end rates of the year, rounded to two places; in the current year of the months
    /// already ended. None when a month that ended has no rate, or before the end of January.
    /// </summary>
    public TaxUniformRate? Uniform(Guid currencyId, int year)
    {
        if (this.koruna.Contains(currencyId))
            return new TaxUniformRate(1, Provisional: false);

        var monthRates = new List<decimal>(YearMonths);

        for (var month = 1; month <= YearMonths; month++)
        {
            var end = new DateOnly(year, month, DateTime.DaysInMonth(year, month));

            if (end > this.today)
                break;

            if (this.Last(currencyId, end, end.AddDays(-MonthEndReach)) is not { } rate)
                return null;

            monthRates.Add(rate);
        }

        if (monthRates.Count == 0)
            return null;

        return new TaxUniformRate(Math.Round(monthRates.Average(), 2, MidpointRounding.AwayFromZero), monthRates.Count < YearMonths);
    }

    /// <summary>
    /// The last rate published from <paramref name="from"/> to <paramref name="day"/>.
    /// </summary>
    private decimal? Last(Guid currencyId, DateOnly day, DateOnly from)
    {
        if (!this.rates.TryGetValue(currencyId, out var rows))
            return null;

        var low = 0;
        var high = rows.Length - 1;
        var found = -1;

        while (low <= high)
        {
            var middle = (low + high) / 2;

            if (rows[middle].Day <= day)
            {
                found = middle;
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return found >= 0 && rows[found].Day >= from ? rows[found].Close : null;
    }
}
