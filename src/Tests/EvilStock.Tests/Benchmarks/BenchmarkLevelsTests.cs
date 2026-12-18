using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Benchmarks;

public class BenchmarkLevelsTests
{
    private const double Tolerance = 1e-9;

    [Test]
    public void APricedLevelIsTheCloseTimesTheEuroAndAWeekendKeepsFridays()
    {
        // Friday 9 January 2026 and the weekend after.
        var series = BenchmarkLevels.FromPrices([Close("2026-01-08", 100), Close("2026-01-09", 110)], [Close("2026-01-08", 25), Close("2026-01-09", 24)], Day("2026-01-07"), Day("2026-01-11"));

        Assert.That(series.Levels, Is.EqualTo(new double?[] { null, 2500, 2640, 2640, 2640 }), "before the first close there is no level");
    }

    [Test]
    public void InflationChainsTheMonthsAndGrowsEvenlyWithinOne()
    {
        // January 2 %, February 1 %.
        var series = BenchmarkLevels.FromInflation([Close("2026-01-31", 2), Close("2026-02-28", 1)], Day("2025-12-31"), Day("2026-03-31"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(series.Level(Day("2025-12-31")), Is.Null, "before the first month there is no index");
            Assert.That(series.Level(Day("2026-01-31")), Is.EqualTo(1.02).Within(Tolerance));
            Assert.That(series.Level(Day("2026-02-14")), Is.EqualTo(1.02 * Math.Sqrt(1.01)).Within(Tolerance), "half of February grows by the root of its change");
            Assert.That(series.Level(Day("2026-02-28")), Is.EqualTo(1.02 * 1.01).Within(Tolerance));
            Assert.That(series.Level(Day("2026-03-31")), Is.EqualTo(1.02 * 1.01).Within(Tolerance), "after the last published month the index stays");
        }
    }

    [Test]
    public void TheSavingsAccountEarnsTheRateOfEachDay()
    {
        // 3.65 % until 3 January, 7.3 % from 4 January.
        var series = BenchmarkLevels.FromRates([Close("2025-06-01", 3.65m), Close("2026-01-04", 7.3m)], Day("2026-01-01"), Day("2026-01-05"));

        Assert.That(series.Levels.Select(static level => level!.Value), Is.EqualTo([1, 1.0001, 1.0001 * 1.0001, 1.0001 * 1.0001 * 1.0002, 1.0001 * 1.0001 * 1.0002 * 1.0002]).Within(Tolerance));
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static DayClose Close(string day, decimal close)
    {
        return new DayClose(Day(day), close);
    }
}
