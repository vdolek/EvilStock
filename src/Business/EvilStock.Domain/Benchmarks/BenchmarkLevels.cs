using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// The daily levels of the benchmarks from the values their sources give.
/// </summary>
public static class BenchmarkLevels
{
    private const double DaysInYear = 365;

    /// <summary>
    /// A priced benchmark: its close in euros times the ČNB rate of the euro, each the last known on or before the day.
    /// </summary>
    public static BenchmarkSeries FromPrices(IReadOnlyList<DayClose> closes, IReadOnlyList<DayClose> euroRates, DateOnly from, DateOnly to)
    {
        var close = new LastKnown(closes);
        var rate = new LastKnown(euroRates);

        return Series(from, to, day => close.At(day) is { } price && rate.At(day) is { } euro ? (double)(price * euro) : null);
    }

    /// <summary>
    /// The Czech inflation from the monthly changes in percent, each dated to the last day of its month: the index
    /// chains the changes, grows evenly by the share of days within a month and stays after the last published month.
    /// </summary>
    public static BenchmarkSeries FromInflation(IReadOnlyList<DayClose> changes, DateOnly from, DateOnly to)
    {
        var months = changes.OrderBy(static change => change.Day).ToList();

        if (months.Count == 0)
            return Series(from, to, static _ => null);

        // The index is 1 at the end of the month before the first change.
        var firstMonth = new DateOnly(months[0].Day.Year, months[0].Day.Month, 1);
        var ends = new Dictionary<int, double>();
        var changesByMonth = months.ToDictionary(static change => MonthKey(change.Day), static change => 1 + ((double)change.Close / 100));
        var level = 1d;

        foreach (var change in months)
        {
            level *= changesByMonth[MonthKey(change.Day)];
            ends[MonthKey(change.Day)] = level;
        }

        var lastLevel = level;
        var lastMonth = MonthKey(months[^1].Day);

        double? Level(DateOnly day)
        {
            if (day < firstMonth)
                return null;

            var key = MonthKey(day);

            if (key > lastMonth)
                return lastLevel;

            var before = key == MonthKey(firstMonth) ? 1d : ends.GetValueOrDefault(key - 1, double.NaN);

            if (!changesByMonth.TryGetValue(key, out var monthChange) || double.IsNaN(before))
                return null;

            var share = day.Day / (double)DateTime.DaysInMonth(day.Year, day.Month);

            return before * Math.Pow(monthChange, share);
        }

        return Series(from, to, Level);
    }

    /// <summary>
    /// The savings account from the rates in percent a year, each dated to the day it holds from: from the first day of
    /// the series every calendar day earns the rate of the day divided by 365.
    /// </summary>
    public static BenchmarkSeries FromRates(IReadOnlyList<DayClose> rates, DateOnly from, DateOnly to)
    {
        var rate = new LastKnown(rates);
        var levels = new double?[to.DayNumber - from.DayNumber + 1];
        double? level = null;

        for (var index = 0; index < levels.Length; index++)
        {
            level = rate.At(from.AddDays(index)) is { } percent ? Accrued(level, percent) : null;
            levels[index] = level;
        }

        return new BenchmarkSeries(from, levels);
    }

    /// <summary>
    /// The level after a day at the rate in percent a year; the first day with a rate starts at 1.
    /// </summary>
    private static double Accrued(double? level, decimal percent)
    {
        return level is { } previous ? previous * (1 + ((double)percent / 100 / DaysInYear)) : 1;
    }

    private static int MonthKey(DateOnly day)
    {
        return (day.Year * 12) + day.Month - 1;
    }

    private static BenchmarkSeries Series(DateOnly from, DateOnly to, Func<DateOnly, double?> level)
    {
        var levels = new double?[to.DayNumber - from.DayNumber + 1];

        for (var index = 0; index < levels.Length; index++)
            levels[index] = level(from.AddDays(index));

        return new BenchmarkSeries(from, levels);
    }

    /// <summary>
    /// The last value on or before a day, for days asked in order.
    /// </summary>
    private sealed class LastKnown(IReadOnlyList<DayClose> values)
    {
        private readonly List<DayClose> ordered = values.OrderBy(static value => value.Day).ToList();

        private int next;

        private decimal? last;

        public decimal? At(DateOnly day)
        {
            while (this.next < this.ordered.Count && this.ordered[this.next].Day <= day)
                this.last = this.ordered[this.next++].Close;

            return this.last;
        }
    }
}
