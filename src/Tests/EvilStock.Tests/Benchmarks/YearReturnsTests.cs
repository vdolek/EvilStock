using EvilBrains.EvilStock.Domain.Benchmarks;

namespace EvilBrains.EvilStock.Tests.Benchmarks;

public class YearReturnsTests
{
    private const double Tolerance = 1e-12;

    [Test]
    public void TheYearsAreCutByThePeriodAndChainIntoItsReturn()
    {
        DayReturn[] days = [Return("2025-12-30", 0.05), Return("2025-12-31", 0.1), Return("2026-01-01", 0.12), Return("2026-01-02", 0.21)];

        var years = YearReturns.Calculate(days);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(years.Select(static year => (year.Year, year.From, year.To)), Is.EqualTo([(2025, Day("2025-12-30"), Day("2025-12-31")), (2026, Day("2026-01-01"), Day("2026-01-02"))]));
            Assert.That(years[0].Return, Is.EqualTo(0.1).Within(Tolerance));
            Assert.That(years[1].Return, Is.EqualTo((1.21 / 1.1) - 1).Within(Tolerance));
            Assert.That(((1 + years[0].Return) * (1 + years[1].Return)) - 1, Is.EqualTo(0.21).Within(Tolerance), "the years chain into the period");
        }
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static DayReturn Return(string day, double value)
    {
        return new DayReturn(Day(day), value);
    }
}
