using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AnnualReturnTests
{
    [TestCase(2025, 12, 18)]
    [TestCase(2023, 3, 1)]
    public void ACalendarYearIsNotAnnualized(int year, int month, int day)
    {
        var dayBefore = new DateOnly(year, month, day);
        var annual = AnnualReturn.OrDefault(0.1, dayBefore, dayBefore.AddYears(1));

        Assert.That(annual, Is.Null, "a period of a calendar year or shorter has no annual rate");
    }

    [Test]
    public void APeriodLongerThanAYearIsAnnualizedByItsDays()
    {
        var annual = AnnualReturn.OrDefault(0.21, new DateOnly(2024, 12, 18), new DateOnly(2026, 12, 18));

        Assert.That(annual, Is.EqualTo(Math.Pow(1.21, 365.0 / 730) - 1).Within(1e-12));
    }
}
