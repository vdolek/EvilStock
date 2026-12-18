using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;

namespace EvilBrains.EvilStock.Tests.Prices.Cnb;

public class CnbRepoRatesTests
{
    [Test]
    public void TheHistoryOfTheCnbParses()
    {
        const string text = "\uFEFFPLATNA_OD|CNB_REPO_SAZBA_V_%\n19951208|11,30\n20261106|4,00";

        Assert.That(CnbRepoRates.Parse(text), Is.EqualTo([new DayClose(new DateOnly(1995, 12, 8), 11.30m), new DayClose(new DateOnly(2026, 11, 6), 4.00m)]));
    }

    [TestCase("19951208|11,30", TestName = "A history without the header is refused")]
    [TestCase("PLATNA_OD|CNB_REPO_SAZBA_V_%\n1995-12-08|11,30", TestName = "A day of another format is refused")]
    [TestCase("PLATNA_OD|CNB_REPO_SAZBA_V_%\n19951208|11,30|1", TestName = "A row of three parts is refused")]
    public void AHistoryOfAnotherShapeIsRefused(string text)
    {
        Assert.That(() => CnbRepoRates.Parse(text), Throws.TypeOf<FormatException>());
    }
}
