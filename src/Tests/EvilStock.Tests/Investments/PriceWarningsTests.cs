using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class PriceWarningsTests
{
    private static readonly Guid Asset = Guid.CreateVersion7();

    private static readonly DateOnly Day = new(2026, 3, 20);

    [TestCase("100", "180", "1.8")]
    [TestCase("100", "50", "2")]
    [TestCase("8123.5", "81.235", "100")]
    public void ACloseFarFromTheOneBeforeIsAJump(string before, string after, string factor)
    {
        var jumps = Jumps([], Close(-1, before), Close(0, after));

        Assert.That(jumps, Is.EqualTo([new PriceJump(Asset, Day, decimal.Parse(factor, CultureInfo.InvariantCulture))]));
    }

    [TestCase("100", "179")]
    [TestCase("100", "56")]
    public void ALargeDaysMoveIsNoJump(string before, string after)
    {
        Assert.That(Jumps([], Close(-1, before), Close(0, after)), Is.Empty);
    }

    [Test]
    public void AStoredSplitExplainsItsDrop()
    {
        AssetSplit split = new(Asset, Day, 10);

        var explained = Jumps([split], Close(-1, "1000"), Close(0, "101"));
        var other = Jumps([split with { Day = Day.AddDays(-1) }], Close(-1, "1000"), Close(0, "101"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(explained, Is.Empty);
            Assert.That(other, Has.Count.EqualTo(1), "a split outside the two closes explains nothing");
        }
    }

    [Test]
    public void AJumpIsReportedForTwoWeeks()
    {
        HistoryPrice[] prices = [Close(-15, "100"), Close(-14, "900"), Close(-1, "900"), Close(0, "901")];

        var last = PriceWarnings.Jumps([Asset], prices, [], Day.AddDays(-1));
        var over = PriceWarnings.Jumps([Asset], prices, [], Day);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(last, Has.Count.EqualTo(1));
            Assert.That(over, Is.Empty);
        }
    }

    [Test]
    public void AnAssetNotHeldHasNoJump()
    {
        Assert.That(PriceWarnings.Jumps([], [Close(-1, "1"), Close(0, "100")], [], Day), Is.Empty);
    }

    private static HistoryPrice Close(int offset, string close)
    {
        return new HistoryPrice(Asset, Day.AddDays(offset), decimal.Parse(close, CultureInfo.InvariantCulture));
    }

    private static IReadOnlyList<PriceJump> Jumps(AssetSplit[] splits, params HistoryPrice[] prices)
    {
        return PriceWarnings.Jumps([Asset], prices, splits, Day);
    }
}
