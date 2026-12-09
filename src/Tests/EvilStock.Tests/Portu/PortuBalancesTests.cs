using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Tests.Portu;

public class PortuBalancesTests
{
    private static readonly Guid Fund = Guid.CreateVersion7();

    [Test]
    public void OnlyTheEndOfADayBelowZeroIsAWarningOnceAHolding()
    {
        var warnings = PortuBalances.Negative(
        [
            new HoldingChange("Main", Fund, "ABC GY", new DateOnly(2026, 1, 6), 1),
            new HoldingChange("Main", Fund, "ABC GY", new DateOnly(2026, 1, 7), -2),
            new HoldingChange("Main", Fund, "ABC GY", new DateOnly(2026, 1, 8), -1),
            new HoldingChange("Other", Fund, "ABC GY", new DateOnly(2026, 1, 7), 0),
        ]);

        Assert.That(warnings, Is.EqualTo(["Main: ABC GY je 2026-01-07 v mínusu"]));
    }
}
