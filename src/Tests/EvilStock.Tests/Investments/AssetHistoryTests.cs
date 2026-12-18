using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AssetHistoryTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid Main = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Fund, AssetKind.Fund, Czk, "FUND GY", "IE0000000001"),
    ];

    [Test]
    public void TheDaysCarryThePositionAndTheProfitSinceTheRangeAndTheTradesTheirPrices()
    {
        HistoryPrice[] prices = [Price("2026-01-05", 100), Price("2026-01-06", 110), Price("2026-01-07", 120)];
        HistoryTransaction[] transactions =
        [
            Transaction("2026-01-05", TransactionKind.Deposit, (Czk, 1000)),
            Transaction("2026-01-05", TransactionKind.Buy, (Czk, -400), (Fund, 4)),
            Transaction("2026-01-07", TransactionKind.Sell, (Fund, -2), (Czk, 240)),
        ];

        var set = AssetHistory.Calculate(Assets, prices, transactions, new HashSet<Guid> { Main }, "isin-IE0000000001", Day("2026-01-06"), Day("2026-01-07"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                set.Days.Select(static day => (day.Price, day.Quantity, day.AverageCost, day.Value, day.Profit)),
                Is.EqualTo([((decimal?)110m, 4m, (decimal?)100m, (decimal?)440m, (decimal?)40m), (120m, 2m, 100m, 240m, 80m)]),
                "the profit counts from the price of the day before the range, the sale's realized part included");
            Assert.That(set.Trades.Select(static trade => (trade.Kind, trade.Quantity, trade.Price, trade.Realized)), Is.EqualTo([(JournalKind.Sell, 2m, 120m, 40m)]), "a buy before the range is no trade of it");
            Assert.That(set.Holding?.Quantity, Is.EqualTo(2m));
            Assert.That(set.SelectionValue, Is.EqualTo(1080m));
        }
    }

    [Test]
    public void APaymentPairedWithPiecesIsABuyAndASaleIsWorthTheCashItLeft()
    {
        var payment = Transaction("2026-01-05", TransactionKind.TransferOut, (Czk, -400));
        HistoryTransaction[] transactions =
        [
            Transaction("2026-01-05", TransactionKind.Deposit, (Czk, 1000)),
            payment,
            Transaction("2026-01-05", TransactionKind.TransferIn, (Fund, 4)) with { TransferOutTransactionId = payment.Id },
            Transaction("2026-01-06", TransactionKind.Sell, (Fund, -2), (Czk, 240), (Czk, -10)),
        ];

        var set = AssetHistory.Calculate(Assets, [Price("2026-01-05", 100), Price("2026-01-06", 120)], transactions, new HashSet<Guid> { Main }, "isin-IE0000000001", from: null, Day("2026-01-06"));

        Assert.That(
            set.Trades.Select(static trade => (trade.Kind, trade.Quantity, trade.Price, trade.Amount)),
            Is.EqualTo([(JournalKind.Buy, 4m, 100m, 400m), (JournalKind.Sell, 2m, 115m, 230m)]),
            "the trades are the buys and sales of the transaction list");
    }

    [Test]
    public void AnAssetTheSelectionDoesNotHoldHasNoHolding()
    {
        var set = AssetHistory.Calculate(Assets, [], [Transaction("2026-01-05", TransactionKind.Deposit, (Czk, 1))], new HashSet<Guid> { Main }, "isin-IE0000000001", from: null, Day("2026-01-05"));

        Assert.That(set.Holding, Is.Null);
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static HistoryPrice Price(string day, decimal close)
    {
        return new HistoryPrice(Fund, Day(day), close);
    }

    private static HistoryTransaction Transaction(string day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            Main,
            Day(day),
            kind,
            TransferOutTransactionId: null,
            Confirmed: false,
            entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity)).ToArray());
    }
}
