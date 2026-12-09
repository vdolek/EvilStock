using EvilBrains.EvilStock.Domain.Trading212;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212ReconciliationTests
{
    private static readonly Trading212PieDetail Pie = new([new Trading212PieInstrument("AAA_US_EQ", 2.5m)], new Trading212PieSettings(7, "Growth"));

    private static readonly Trading212Position[] Positions = [new(new Trading212Instrument("AAA_US_EQ", "US0000000001", "USD"), 3.5m, 2.5m)];

    private static readonly Trading212Summary Summary = new("CZK", new Trading212Cash(100, 20, 30));

    [Test]
    public void MatchingBalancesGiveNoWarning()
    {
        Trading212Balance[] balances = [new(7, "AAA_US_EQ", Currency: null, 2.5m), new(PieId: null, "AAA_US_EQ", Currency: null, 1), new(PieId: null, Ticker: null, "CZK", 150)];

        Assert.That(Compare(balances, piesRead: true), Is.Empty);
    }

    [Test]
    public void ADifferenceNamesThePortfolioTheInstrumentAndBothQuantities()
    {
        Trading212Balance[] balances = [new(7, "AAA_US_EQ", Currency: null, 2), new(PieId: null, "AAA_US_EQ", Currency: null, 1), new(PieId: null, Ticker: null, "CZK", 149)];

        Assert.That(
            Compare(balances, piesRead: true),
            Is.EqualTo(["Growth, AAA_US_EQ: v evidenci 2, v Trading 212 2.5", "Mimo Pies, CZK: v evidenci 149, v Trading 212 150"]));
    }

    [Test]
    public void UnreadPiesAreNotCompared()
    {
        Trading212Balance[] balances = [new(7, "AAA_US_EQ", Currency: null, 2), new(PieId: null, "AAA_US_EQ", Currency: null, 1), new(PieId: null, Ticker: null, "CZK", 150)];

        Assert.That(Compare(balances, piesRead: false), Is.Empty);
    }

    private static List<string> Compare(Trading212Balance[] balances, bool piesRead)
    {
        return Trading212Reconciliation.Compare(new Trading212ReconciliationInput(balances, piesRead ? [Pie] : [], piesRead, Positions, Summary, "Mimo Pies"));
    }
}
