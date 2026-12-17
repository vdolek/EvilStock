using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Tests.Projections;

public class ProjectionStepsTests
{
    [Test]
    public void StepsEndEachMonthAndTheRestOfTheCurrentMonthIsItsShare()
    {
        var steps = ProjectionSteps.Between(new DateOnly(2026, 12, 17), new DateOnly(2027, 2, 28));

        ProjectionStep[] expected =
        [
            new(new DateOnly(2026, 12, 31), 14 / 31d),
            new(new DateOnly(2027, 1, 31), 1),
            new(new DateOnly(2027, 2, 28), 1),
        ];

        Assert.That(steps, Is.EqualTo(expected));
    }

    [Test]
    public void AnEndWithinAMonthIsTheLastStepWithItsShare()
    {
        var steps = ProjectionSteps.Between(new DateOnly(2026, 12, 31), new DateOnly(2027, 2, 14));

        ProjectionStep[] expected = [new(new DateOnly(2027, 1, 31), 1), new(new DateOnly(2027, 2, 14), 0.5)];

        Assert.That(steps, Is.EqualTo(expected));
    }

    [Test]
    public void AnEndWithinTheCurrentMonthIsOneStep()
    {
        var steps = ProjectionSteps.Between(new DateOnly(2027, 4, 10), new DateOnly(2027, 4, 25));

        Assert.That(steps, Is.EqualTo([new ProjectionStep(new DateOnly(2027, 4, 25), 0.5)]));
    }
}
