namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// An amount in koruna as the API answers it: rounded to the haléř, half away from zero.
/// </summary>
internal static class Koruna
{
    public static decimal Round(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal? Round(decimal? amount)
    {
        return amount is { } value ? Round(value) : null;
    }

    public static double Round(double amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
