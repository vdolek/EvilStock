using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Tests.Projections;

/// <summary>
/// The simulation against the lognormal distribution it samples, on generated inputs without deposits.
/// </summary>
[Parallelizable(ParallelScope.Children)]
public class RandomProjectionTests
{
    // The 90th percentile of the standard normal distribution.
    private const double Decile = 1.2815515655;

    private static readonly int[] Seeds = Enumerable.Range(1, 20).ToArray();

    [TestCaseSource(nameof(Seeds))]
    public void ThePercentilesFollowTheClosedForm(int seed)
    {
        var random = new Random(seed);
        var today = new DateOnly(2026, 12, 31);
        var meanLogReturn = (random.NextDouble() - 0.3) / 100;
        var deviation = 0.01 + (random.NextDouble() * 0.19);
        var value = (decimal)random.Next(1_000, 10_000_000);
        var months = random.Next(1, 121);
        var basis = new ProjectionBasis(today.AddYears(-1), today, 12, meanLogReturn, deviation, 0, 0, 0);
        var steps = ProjectionSteps.Between(today, today.AddMonths(months));

        var last = Projection.Simulate(basis, meanLogReturn, deviation, value, value, steps, DepositMode.None)[^1];

        var drift = months * meanLogReturn;
        var spread = deviation * Math.Sqrt(months);
        var start = (double)value;

        // Within a few standard errors of a quantile of the paths.
        using (Assert.EnterMultipleScope())
        {
            Assert.That(Math.Log(last.Pessimistic.Value / start), Is.EqualTo(drift - (Decile * spread)).Within(0.06 * spread));
            Assert.That(Math.Log(last.Realistic.Value / start), Is.EqualTo(drift).Within(0.05 * spread));
            Assert.That(Math.Log(last.Optimistic.Value / start), Is.EqualTo(drift + (Decile * spread)).Within(0.06 * spread));
            Assert.That(last.LossProbability, Is.EqualTo(Phi(-drift / spread)).Within(0.02), "the share of paths below the invested amount");
        }
    }

    /// <summary>
    /// The standard normal distribution function by Simpson's rule.
    /// </summary>
    private static double Phi(double x)
    {
        const int intervals = 200;

        var width = x / intervals;
        var sum = 0d;

        for (var index = 0; index <= intervals; index++)
        {
            var weight = index is 0 or intervals ? 1 : 2 + (2 * (index % 2));

            sum += weight * Math.Exp(-Math.Pow(index * width, 2) / 2);
        }

        return 0.5 + (sum * width / 3 / Math.Sqrt(2 * Math.PI));
    }
}
