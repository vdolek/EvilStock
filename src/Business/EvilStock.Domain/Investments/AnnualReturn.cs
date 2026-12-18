namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The annual rate of a return over a period.
/// </summary>
public static class AnnualReturn
{
    private const double DaysInYear = 365;

    /// <summary>
    /// The annual rate of <paramref name="periodReturn"/> from the close of <paramref name="dayBefore"/> to
    /// <paramref name="to"/>; none for a period of a calendar year or shorter.
    /// </summary>
    public static double? OrDefault(double periodReturn, DateOnly dayBefore, DateOnly to)
    {
        var length = to.DayNumber - dayBefore.DayNumber;

        return dayBefore.AddYears(1) < to ? Math.Pow(1 + periodReturn, DaysInYear / length) - 1 : null;
    }
}
