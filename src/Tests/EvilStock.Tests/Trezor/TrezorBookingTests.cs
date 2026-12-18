using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;

namespace EvilBrains.EvilStock.Tests.Trezor;

public class TrezorBookingTests
{
    private static readonly DateOnly Day = new(2026, 1, 5);

    [Test]
    public void AReceivedTransactionBringsInEachCoinOnce()
    {
        var booking = TrezorBooking.Book([[Row(TrezorRowType.Received, "tx1", "own1", 1, "BTC"), Row(TrezorRowType.Received, "tx1", "own2", 2, "BTC")]]);

        Assert.That(Booked(booking), Is.EqualTo([("BTC", TransactionKind.TransferIn, 3m)]));
    }

    [Test]
    public void ASentTransactionTakesOutWhatGoesElsewhereAndPaysItsFee()
    {
        var booking = TrezorBooking.Book([[Row(TrezorRowType.Received, "tx0", "own1", 5, "XRP"), Row(TrezorRowType.Sent, "tx1", "other", 2, "XRP", fee: 0.1m)]]);

        Assert.That(Booked(booking), Is.EqualTo([("XRP", TransactionKind.TransferIn, 5m), ("XRP", TransactionKind.Fee, -0.1m), ("XRP", TransactionKind.TransferOut, -2m)]));
    }

    [Test]
    public void ARowOfAnotherTypeToAnOwnAddressComesIn()
    {
        IReadOnlyList<TrezorRow> file =
        [
            Row(TrezorRowType.Received, "tx0", "own1", 1, "BNB"),
            Row(TrezorRowType.Sent, "tx1", "contract", 0.5m, "BNB", fee: 0.01m),
            Row(TrezorRowType.Sent, "tx1", "own1", 700, "COAI"),
        ];

        var booking = TrezorBooking.Book([file]);

        Assert.That(Booked(booking).Skip(1), Is.EqualTo([("BNB", TransactionKind.Fee, -0.01m), ("BNB", TransactionKind.TransferOut, -0.5m), ("COAI", TransactionKind.TransferIn, 700m)]));
    }

    [TestCase(TrezorRowType.Failed)]
    [TestCase(TrezorRowType.Self)]
    public void AFailedTransactionAndOneToTheAccountItselfAreOnlyTheirFee(TrezorRowType type)
    {
        var booking = TrezorBooking.Book([[Row(type, "tx1", "own1", 1, "BNB", fee: 0.01m)]]);

        Assert.That(Booked(booking), Is.EqualTo([("BNB", TransactionKind.Fee, -0.01m)]));
    }

    [Test]
    public void ATransactionToTwoAccountsComesIntoBoth()
    {
        var booking = TrezorBooking.Book([[Row(TrezorRowType.Received, "tx1", "first", 1, "BTC")], [Row(TrezorRowType.Received, "tx1", "second", 2, "BTC")]]);

        Assert.That(Booked(booking), Is.EqualTo([("BTC", TransactionKind.TransferIn, 1m), ("BTC", TransactionKind.TransferIn, 2m)]));
    }

    [Test]
    public void ATokenWithoutAPriceSourceIsSkippedAndNamed()
    {
        var booking = TrezorBooking.Book([[Row(TrezorRowType.Received, "tx1", "own1", 1000, "FREE"), Row(TrezorRowType.Received, "tx2", "own1", 1, "ETH")]]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Booked(booking), Is.EqualTo([("ETH", TransactionKind.TransferIn, 1m)]));
            Assert.That(booking.SkippedTokens, Is.EqualTo(["FREE"]));
        }
    }

    [Test]
    public void ATransferBetweenTwoAccountsIsOutOfOneAndIntoTheOther()
    {
        var booking = TrezorBooking.Book(
        [
            [Row(TrezorRowType.Received, "tx0", "first", 1, "ETH"), Row(TrezorRowType.Sent, "tx1", "second", 100, "WEPE", fee: 0.001m, feeUnit: "ETH")],
            [Row(TrezorRowType.Received, "tx1", "second", 100, "WEPE")],
        ]);

        Assert.That(Booked(booking).Skip(1), Is.EqualTo([("ETH", TransactionKind.Fee, -0.001m), ("WEPE", TransactionKind.TransferOut, -100m), ("WEPE", TransactionKind.TransferIn, 100m)]));
    }

    [Test]
    public void TheSameFileTwiceIsBookedOnce()
    {
        IReadOnlyList<TrezorRow> file = [Row(TrezorRowType.Received, "tx1", "own1", 1, "SOL")];

        Assert.That(TrezorBooking.Book([file, file]).Transactions, Has.Count.EqualTo(1));
    }

    private static List<(string Coin, TransactionKind Kind, decimal Quantity)> Booked(TrezorBookingResult booking)
    {
        return booking.Transactions.Select(static transaction => (transaction.Coin, transaction.Kind, transaction.Quantity)).ToList();
    }

    private static TrezorRow Row(TrezorRowType type, string transactionId, string address, decimal amount, string unit, decimal fee = 0, string? feeUnit = null)
    {
        return new TrezorRow(2, Day, type, transactionId, fee, feeUnit ?? unit, address, amount, unit, []);
    }
}
