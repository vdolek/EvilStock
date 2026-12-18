using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AnnualReturnTests
{
    [TestCase("2025-12-18", "2026-12-18")]
    [TestCase("2023-03-01", "2024-03-01")]
    [TestCase("2023-02-28", "2024-02-29")]
    public void ACalendarYearIsNotAnnualized(string dayBefore, string to)
    {
        var annual = AnnualReturn.OrDefault(0.1, Day(dayBefore), Day(to));

        Assert.That(annual, Is.Null, "a period of a calendar year or shorter has no annual rate");
    }

    [Test]
    public void APeriodLongerThanAYearIsAnnualizedByItsDays()
    {
        var annual = AnnualReturn.OrDefault(0.21, new DateOnly(2024, 12, 18), new DateOnly(2026, 12, 18));

        Assert.That(annual, Is.EqualTo(Math.Pow(1.21, 365.0 / 730) - 1).Within(1e-12));
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
