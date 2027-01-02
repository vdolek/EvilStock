using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Shares;

namespace EvilBrains.EvilStock.Tests.Shares;

public class ShareHoldingsTests
{
    [Test]
    public void AHoldingIsTakenAtTheEndOfTheDay()
    {
        ShareChange[] changes =
        [
            new(new DateOnly(2026, 2, 15), -4),
            new(new DateOnly(2026, 2, 15), 4),
            new(new DateOnly(2026, 5, 15), 3),
            new(new DateOnly(2026, 5, 20), -5),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ShareHoldings.FirstShortfall(changes[..2]), Is.Null, "a sale listed before the vesting of its day");
            Assert.That(ShareHoldings.FirstShortfall(changes), Is.EqualTo(new ShareShortfall(new DateOnly(2026, 5, 20), -2)));
        }
    }

    [Test]
    public void ASplitThatWouldLeaveASaleShortIsLeftOut()
    {
        ShareChange[] entries = [new(new DateOnly(2026, 1, 15), 10), new(new DateOnly(2026, 3, 15), -8)];
        StockSplit[] splits = [new(new DateOnly(2026, 2, 1), 0.25m), new(new DateOnly(2026, 4, 1), 2)];

        var bookable = ShareHoldings.Bookable(entries, splits);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bookable.LeftOut, Is.EqualTo([new DateOnly(2026, 2, 1)]));
            Assert.That(bookable.Changes, Is.EqualTo([new ShareChange(new DateOnly(2026, 4, 1), 2)]), "the other splits are booked");
        }
    }

    [Test]
    public void ASplitAddsToTheSharesHeldBeforeItsDay()
    {
        ShareChange[] entries =
        [
            new(new DateOnly(2026, 2, 15), 10),
            new(new DateOnly(2026, 3, 1), 5),
            new(new DateOnly(2026, 3, 1), -3),
            new(new DateOnly(2026, 4, 1), 2),
        ];
        StockSplit[] splits = [new(new DateOnly(2026, 5, 1), 0.5m), new(new DateOnly(2026, 1, 1), 4), new(new DateOnly(2026, 3, 1), 3)];

        Assert.That(
            ShareHoldings.SplitChanges(entries, splits),
            Is.EqualTo([new ShareChange(new DateOnly(2026, 3, 1), 20), new ShareChange(new DateOnly(2026, 5, 1), -17)]),
            "nothing is held before the first entry, and an entry of the split's day counts its new pieces");
    }
}
