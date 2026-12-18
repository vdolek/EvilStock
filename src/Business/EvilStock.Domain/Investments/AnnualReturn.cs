namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The annual rate of a return over a period.
/// </summary>
public static class AnnualReturn
{
    private const double DaysInYear = 365;

    /// <summary>
    /// The annual rate of <paramref name="periodReturn"/> over <paramref name="length"/> days; none for a period of a
    /// year or shorter.
    /// </summary>
    public static double? OrDefault(double periodReturn, int length)
    {
        return length > DaysInYear ? Math.Pow(1 + periodReturn, DaysInYear / length) - 1 : null;
    }
}
