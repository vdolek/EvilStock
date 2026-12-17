using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Tests.Projections;

public class PercentilesTests
{
    [TestCase(0.1, 1.4)]
    [TestCase(0.5, 3)]
    [TestCase(0.9, 4.6)]
    [TestCase(1, 5)]
    public void APercentileInterpolatesBetweenTheRanksAroundIt(double share, double expected)
    {
        Assert.That(Percentiles.Of([1, 2, 3, 4, 5], share), Is.EqualTo(expected).Within(1e-12));
    }
}
