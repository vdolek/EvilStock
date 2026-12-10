using EvilBrains.EvilStock.Domain.AnyCoin;

namespace EvilBrains.EvilStock.Tests.AnyCoin;

public class AnyCoinPairingTests
{
    [TestCase("2026-01-05", "1.05", true)]
    [TestCase("2026-01-05", "1", true)]
    [TestCase("2025-11-05", "1.02", true)]
    [TestCase("2026-01-05", "1.0501", false)]
    [TestCase("2026-01-05", "0.99", false)]
    [TestCase("2026-01-06", "1.02", false)]
    public void AnArrivalPairsWithAnEarlierPurchaseOfAtMostFivePercentMore(string purchaseDay, decimal quantity, bool paired)
    {
        var purchase = Purchase("BTC", purchaseDay, quantity);
        var arrival = Arrival("BTC", "2026-01-05", 1);

        Assert.That(AnyCoinPairing.Pair([purchase], [arrival]).Pairs, Has.Count.EqualTo(paired ? 1 : 0));
    }

    [Test]
    public void ArrivalsTakeThePurchasesInOrderAndTwoFittingPurchasesAreAWarning()
    {
        var first = Purchase("ETH", "2026-01-02", 1.01m);
        var second = Purchase("ETH", "2026-01-03", 1.02m);
        var other = Purchase("SOL", "2026-01-03", 1.02m);
        var arrival = Arrival("ETH", "2026-01-04", 1);

        var ambiguous = AnyCoinPairing.Pair([first, second, other], [arrival]);
        var earlier = Arrival("ETH", "2026-01-03", 1);
        var ordered = AnyCoinPairing.Pair([first, other], [Arrival("ETH", "2026-01-05", 1), earlier]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((ambiguous.Pairs, ambiguous.Ambiguous), Is.EqualTo(((IReadOnlyList<AnyCoinPair>)[], (IReadOnlyList<AnyCoinArrival>)[arrival])));
            Assert.That(ordered.Pairs, Is.EqualTo([new AnyCoinPair(first.RawRecordId, earlier.TransactionId)]), "the earlier arrival takes the purchase");
        }
    }

    private static AnyCoinPurchase Purchase(string coin, string day, decimal quantity)
    {
        return new AnyCoinPurchase(Guid.CreateVersion7(), coin, DateOnly.Parse(day, CultureInfo.InvariantCulture), quantity);
    }

    private static AnyCoinArrival Arrival(string coin, string day, decimal quantity)
    {
        return new AnyCoinArrival(Guid.CreateVersion7(), coin, DateOnly.Parse(day, CultureInfo.InvariantCulture), quantity);
    }
}
