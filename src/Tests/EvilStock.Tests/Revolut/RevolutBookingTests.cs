using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Revolut;

namespace EvilBrains.EvilStock.Tests.Revolut;

public class RevolutBookingTests
{
    [Test]
    public void ABuyIsADepositAndABuyOfTheQuantityLessTheFeesShare()
    {
        var booking = Book("BTC,Buy,0.001,\"2,000,000.00 CZK\",\"2,000.00 CZK\",30.00 CZK,\"Jan 3, 2024, 6:55:45 PM\"");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                Describe(booking),
                Is.EqualTo([
                    (TransactionKind.Deposit, new[] { ("CZK", 2000m) }),
                    (TransactionKind.Buy, [("CZK", -2000m), ("BTC", 0.000985m)]),
                ]));
            Assert.That(booking.Transactions.Select(static transaction => transaction.Fee), Is.EqualTo(new decimal?[] { null, 30m }), "the buy carries its fee");
        }
    }

    [Test]
    public void ASaleIsASaleAndAWithdrawalOfTheValueLessTheFee()
    {
        var booking = Book("DOGE,Sell,1000,2.00 CZK,\"2,000.00 CZK\",30.00 CZK,\"Feb 1, 2024, 9:05:00 AM\"");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                Describe(booking),
                Is.EqualTo([
                    (TransactionKind.Sell, new[] { ("DOGE", -1000m), ("CZK", 1970m) }),
                    (TransactionKind.Withdrawal, [("CZK", -1970m)]),
                ]));
            Assert.That(booking.Transactions.Select(static transaction => transaction.Fee), Is.EqualTo(new decimal?[] { 30m, null }), "the sale carries its fee");
        }
    }

    [Test]
    public void ASendTakesItsFeeInCoinsOnTop()
    {
        var booking = Book("ETH,Send,0.5,\"50,000.00 CZK\",\"25,000.00 CZK\",50.00 CZK,\"Mar 1, 2024, 12:00:00 PM\"");

        Assert.That(
            Describe(booking),
            Is.EqualTo([
                (TransactionKind.TransferOut, new[] { ("ETH", -0.5m) }),
                (TransactionKind.Fee, [("ETH", -0.001m)]),
            ]));
    }

    [Test]
    public void AnExchangeMovesTheSalesProceedsToThePortfolioOfTheBoughtCoin()
    {
        var booking = Book(
            "XRP,Buy,100,20.00 CZK,\"2,050.00 CZK\",20.50 CZK,\"Aug 31, 2025, 11:26:06 PM\"",
            "BNB,Sell,0.2,\"10,000.00 CZK\",\"2,000.00 CZK\",20.00 CZK,\"Aug 31, 2025, 11:26:06 PM\"");
        var transfers = booking.Transactions.Where(static transaction => transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                booking.Transactions.Select(static transaction => (transaction.Portfolio, transaction.Kind, transaction.Entries.Select(static entry => (entry.Symbol, entry.Quantity)).ToArray())),
                Is.EqualTo([
                    ("BNB", TransactionKind.Sell, new[] { ("BNB", -0.2m), ("CZK", 1980m) }),
                    ("BNB", TransactionKind.TransferOut, [("CZK", -1980m)]),
                    ("XRP", TransactionKind.TransferIn, [("CZK", 1980m)]),
                    ("XRP", TransactionKind.Buy, [("CZK", -1980m), ("XRP", 99m)]),
                ]),
                "the buy pays the sale's proceeds and credits the quantity less its fee's share");
            Assert.That(booking.Transactions.Select(static transaction => transaction.Fee), Is.EqualTo(new decimal?[] { 20m, null, null, 20.50m }), "the sale and the buy carry their own row's fee");
            Assert.That(transfers[1].TransferOutKey, Is.EqualTo(transfers[0].DedupeKey), "the transfer in pairs with the transfer out");
            Assert.That(booking.Unbooked, Is.Empty);
        }
    }

    [Test]
    public void ASaleAndABuyOfTheSameAssetOrInAnotherCurrencyAreNoExchange()
    {
        var booking = Book(
            "GRAM,Buy,10,50.00 CZK,500.00 CZK,0.00 CZK,\"Aug 31, 2025, 11:26:06 PM\"",
            "TON,Sell,10,50.00 CZK,500.00 CZK,0.00 CZK,\"Aug 31, 2025, 11:26:06 PM\"",
            "XRP,Buy,10,2.00 EUR,20.00 EUR,0.00 EUR,\"Sep 1, 2025, 10:00:00 AM\"",
            "BNB,Sell,0.1,200.00 CZK,20.00 CZK,0.00 CZK,\"Sep 1, 2025, 10:00:00 AM\"");

        Assert.That(booking.Transactions.Select(static transaction => transaction.Kind), Has.None.EqualTo(TransactionKind.TransferOut));
    }

    [Test]
    public void ARewardAddsCoinsAStakeNothingAndTonIsKeptAsGram()
    {
        var booking = Book(
            "TON,Staking reward,0.5,,,,\"Mar 4, 2024, 1:00:00 AM\"",
            "TON,Learn reward,0.2,,,,\"Mar 4, 2024, 2:00:00 AM\"",
            "TON,Stake,10,50.00 CZK,500.00 CZK,0.00 CZK,\"Mar 5, 2024, 1:00:00 AM\"");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                Describe(booking),
                Is.EqualTo([(TransactionKind.StakingReward, new[] { ("GRAM", 0.5m) }), (TransactionKind.Reward, new[] { ("GRAM", 0.2m) })]),
                "only a reward for staking is an income of the holder");
            Assert.That(booking.Transactions[0].Portfolio, Is.EqualTo("GRAM"), "the portfolio is named by the asset");
            Assert.That(booking.Unbooked.Select(static row => row.Type), Is.EqualTo([RevolutRowType.Stake]));
        }
    }

    [Test]
    public void EveryPartOfARowHasItsOwnKeyOfTheRow()
    {
        var booking = Book("BTC,Buy,0.001,\"2,000,000.00 CZK\",\"2,000.00 CZK\",30.00 CZK,\"Jan 3, 2024, 6:55:45 PM\"");
        var keys = booking.Transactions.Select(static transaction => transaction.DedupeKey).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(keys, Is.Unique);
            Assert.That(keys.Select(RevolutBooking.RowKey), Is.All.EqualTo(booking.Transactions[0].Row.Key));
        }
    }

    private static RevolutBookingResult Book(params string[] lines)
    {
        var rows = RevolutStatement.Parse($"{RevolutStatement.Header}\n{string.Join('\n', lines)}\n", new DateOnly(2000, 1, 1), new DateOnly(2026, 12, 31));

        return RevolutBooking.Book(rows);
    }

    private static List<(TransactionKind Kind, (string Symbol, decimal Quantity)[] Entries)> Describe(RevolutBookingResult booking)
    {
        return booking.Transactions.Select(static transaction => (transaction.Kind, transaction.Entries.Select(static entry => (entry.Symbol, entry.Quantity)).ToArray())).ToList();
    }
}
