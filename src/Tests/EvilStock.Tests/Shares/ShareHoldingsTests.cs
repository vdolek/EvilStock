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
}
