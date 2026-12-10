using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class CryptoExchangesTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);

    private static readonly Guid AccountId = Guid.NewGuid();

    private static readonly Guid Xrp = Guid.NewGuid();

    private static readonly Guid Bnb = Guid.NewGuid();

    [TestCase(0, true)]
    [TestCase(1, true)]
    [TestCase(2, false)]
    [TestCase(-1, false)]
    public void ACoinReceivedOnTheSameDayOrTheNextFits(int days, bool fits)
    {
        var received = Transfer(TransactionKind.TransferIn, Bnb) with { Day = Monday.AddDays(days) };

        Assert.That(CryptoExchanges.Fits(Transfer(TransactionKind.TransferOut, Xrp), received), Is.EqualTo(fits));
    }

    [Test]
    public void TheSameCoinOrAnotherAccountDoesNotFit()
    {
        var given = Transfer(TransactionKind.TransferOut, Xrp);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(CryptoExchanges.Fits(given, Transfer(TransactionKind.TransferIn, Xrp)), Is.False, "an exchange receives another coin");
            Assert.That(CryptoExchanges.Fits(given, Transfer(TransactionKind.TransferIn, Bnb) with { AccountId = Guid.NewGuid() }), Is.False, "an exchange stays in one account");
        }
    }

    private static CryptoTransfer Transfer(TransactionKind kind, Guid assetId)
    {
        return new CryptoTransfer(Guid.NewGuid(), kind, Monday, AccountId, assetId, Quantity: 1, TransactionId: null);
    }
}
