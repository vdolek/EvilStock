namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The future value of a selection as a geometric Brownian motion of monthly log returns with monthly deposits,
/// simulated on <see cref="Paths"/> paths from a fixed seed.
/// </summary>
public static class Projection
{
    public const int Paths = 10_000;

    private const int Seed = 1;

    /// <summary>
    /// The steps from today's <paramref name="value"/> and <paramref name="invested"/> amount with the
    /// <paramref name="meanLogReturn"/> and the <paramref name="deviation"/> of a month. A step's return and
    /// deposit scale by its fraction of the month; all paths draw a step before the next one, so a later end keeps the
    /// earlier steps.
    /// </summary>
    public static IReadOnlyList<ProjectedMonth> Simulate(
        ProjectionBasis basis,
        double meanLogReturn,
        double deviation,
        decimal value,
        decimal invested,
        IReadOnlyList<ProjectionStep> steps,
        DepositMode mode)
    {
        var source = new NormalSource(Seed);
        var values = new double[Paths];
        var sorted = new double[Paths];
        var investedSoFar = (double)invested;
        List<ProjectedMonth> months = [];

        Array.Fill(values, Math.Max(0, (double)value));

        foreach (var step in steps)
        {
            var deposit = basis.MonthlyDeposit(mode, step.Day) * step.Fraction;
            var drift = meanLogReturn * step.Fraction;
            var spread = deviation * Math.Sqrt(step.Fraction);
            var losses = 0;

            investedSoFar += deposit;

            for (var path = 0; path < Paths; path++)
            {
                values[path] = (values[path] * Math.Exp(drift + (spread * source.Next()))) + deposit;

                if (values[path] < investedSoFar)
                    losses++;
            }

            values.CopyTo(sorted, 0);
            Array.Sort(sorted);

            months.Add(new ProjectedMonth(
                step.Day,
                deposit,
                investedSoFar,
                Scenario(sorted, 0.1, investedSoFar),
                Scenario(sorted, 0.5, investedSoFar),
                Scenario(sorted, 0.9, investedSoFar),
                losses / (double)Paths));
        }

        return months;
    }

    private static ProjectedScenario Scenario(double[] sorted, double share, double invested)
    {
        var value = Percentiles.Of(sorted, share);

        return new ProjectedScenario(value, value - invested);
    }
}
