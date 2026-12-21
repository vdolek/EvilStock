using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Tests.Projections;

public class ProjectionTests
{
    private static readonly DateOnly Today = new(2026, 12, 31);

    private static readonly ProjectionBasis Basis = new(new DateOnly(2025, 1, 1), Today, 24, 0.005, 0.04, 1000, 800, 20);

    [Test]
    public void TheSameInputsGiveTheSameNumbers()
    {
        var steps = ProjectionSteps.Between(Today, new DateOnly(2028, 12, 31));

        var first = Projection.Simulate(Basis, Basis.MeanLogReturn, Basis.Deviation, 100_000, 80_000, steps, DepositMode.Trend);
        var second = Projection.Simulate(Basis, Basis.MeanLogReturn, Basis.Deviation, 100_000, 80_000, steps, DepositMode.Trend);

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void WithoutDeviationEveryScenarioCompoundsTheReturnWithTheDeposits()
    {
        var basis = Basis with { MeanLogReturn = Math.Log(1.01), Deviation = 0, AverageDeposit = 100 };

        // Half of February is left, with half a month's return and deposit.
        var months = Projection.Simulate(basis, basis.MeanLogReturn, basis.Deviation, 1000, 900, ProjectionSteps.Between(new DateOnly(2027, 2, 14), new DateOnly(2027, 4, 30)), DepositMode.Average);
        var february = (1000 * Math.Pow(1.01, 0.5)) + 50;
        var march = (february * 1.01) + 100;
        var april = (march * 1.01) + 100;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(months.Select(static month => month.Pessimistic.Value), Is.EqualTo([february, march, april]).Within(1e-9));
            Assert.That(months.Select(static month => month.Optimistic.Value), Is.EqualTo([february, march, april]).Within(1e-9));
            Assert.That(months.Select(static month => month.Invested), Is.EqualTo([950, 1050, 1150]).Within(1e-9), "invested is today's amount plus the deposits");
            Assert.That(months[^1].Realistic.Profit, Is.EqualTo(april - 1150).Within(1e-9));
        }
    }

    [Test]
    public void WithoutDepositsThePercentilesFollowTheLognormalDistribution()
    {
        var months = Projection.Simulate(Basis, Basis.MeanLogReturn, Basis.Deviation, 1000, 1000, ProjectionSteps.Between(Today, new DateOnly(2027, 12, 31)), DepositMode.None);
        var last = months[^1];
        var drift = 12 * Basis.MeanLogReturn;
        var spread = Basis.Deviation * Math.Sqrt(12);

        // The 10th and the 90th percentile of the standard normal distribution lie 1.2816 from the mean.
        using (Assert.EnterMultipleScope())
        {
            Assert.That(last.Pessimistic.Value, Is.EqualTo(1000 * Math.Exp(drift - (1.2816 * spread))).Within(1).Percent);
            Assert.That(last.Realistic.Value, Is.EqualTo(1000 * Math.Exp(drift)).Within(1).Percent);
            Assert.That(last.Optimistic.Value, Is.EqualTo(1000 * Math.Exp(drift + (1.2816 * spread))).Within(1).Percent);
        }
    }

    [Test]
    public void TheLossProbabilityIsTheShareOfPathsBelowTheInvestedAmount()
    {
        // A month's log return is half a deviation above zero, so 30.85 % of the paths end below the start.
        var basis = Basis with { MeanLogReturn = 0.05, Deviation = 0.1 };

        var month = Projection.Simulate(basis, basis.MeanLogReturn, basis.Deviation, 1000, 1000, ProjectionSteps.Between(Today, new DateOnly(2027, 1, 31)), DepositMode.None).Single();

        Assert.That(month.LossProbability, Is.EqualTo(0.3085).Within(0.015));
    }

    [Test]
    public void TheTrendCountsADepositBelowZeroAsZero()
    {
        // 300 and 200 in the two months of the history.
        var basis = Basis with { Months = 2, DepositIntercept = 300, DepositSlope = -100 };

        var months = Projection.Simulate(basis, basis.MeanLogReturn, basis.Deviation, 1000, 1000, ProjectionSteps.Between(Today, new DateOnly(2027, 3, 31)), DepositMode.Trend);

        Assert.That(months.Select(static month => month.Deposit), Is.EqualTo([100, 0, 0]));
    }

    [Test]
    public void ALaterEndKeepsTheEarlierMonths()
    {
        var shorter = Projection.Simulate(Basis, Basis.MeanLogReturn, Basis.Deviation, 1000, 1000, ProjectionSteps.Between(Today, new DateOnly(2027, 6, 30)), DepositMode.Average);
        var longer = Projection.Simulate(Basis, Basis.MeanLogReturn, Basis.Deviation, 1000, 1000, ProjectionSteps.Between(Today, new DateOnly(2030, 6, 30)), DepositMode.Average);

        Assert.That(longer.Take(shorter.Count), Is.EqualTo(shorter));
    }

    [Test]
    public void TheValueDoesNotFallBelowZero()
    {
        var months = Projection.Simulate(Basis, Basis.MeanLogReturn, Basis.Deviation, -500, 0, ProjectionSteps.Between(Today, new DateOnly(2027, 6, 30)), DepositMode.None);

        Assert.That(months.Select(static month => month.Pessimistic.Value), Is.All.GreaterThanOrEqualTo(0));
    }
}
