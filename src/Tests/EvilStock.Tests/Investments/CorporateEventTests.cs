using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Investments;

public class CorporateEventTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Old = Guid.CreateVersion7();

    private static readonly Guid New = Guid.CreateVersion7();

    private static readonly Guid Portfolio = Guid.CreateVersion7();

    private static readonly Guid Account = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Old, AssetKind.Stock, Czk, "OLD"),
        new(New, AssetKind.Stock, Czk, "NEW"),
    ];

    private static readonly HistoryPrice[] Prices =
    [
        new(Old, Day("2026-01-05"), 100),
        new(Old, Day("2026-03-10"), 80),
        new(New, Day("2026-03-10"), 100),
    ];

    [TestCase(true, "2026-01-05")]
    [TestCase(false, "2026-03-10")]
    public void ASpinOffMovesItsShareOfTheCostToTheNewLots(bool keeps, string acquired)
    {
        var lots = Lots([Buy("2026-01-05", 10, 1000), SpinOff(keeps)]);

        Assert.That(
            lots.Open.Select(static lot => (lot.AssetId, lot.Acquired, lot.Quantity, lot.Cost!.Amount)),
            Is.EquivalentTo([(Old, Day("2026-01-05"), 10m, 800m), (New, Day(acquired), 2m, 200m)]));
    }

    [Test]
    public void AMergerCarriesTheLotsToTheNewAssetAndDisposesNothing()
    {
        var lots = Lots([Buy("2026-01-05", 5, 500), Buy("2026-02-05", 5, 700), Merger(removed: 10, credited: 4)]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                lots.Open.Select(static lot => (lot.AssetId, lot.Acquired, lot.Quantity, lot.Cost!.Amount)),
                Is.EquivalentTo([(New, Day("2026-01-05"), 2m, 500m), (New, Day("2026-02-05"), 2m, 700m)]));
            Assert.That(lots.Disposals, Is.Empty);
            Assert.That(lots.Warnings, Is.Empty);
        }
    }

    [Test]
    public void ASpinOffChangesNeitherTheProfitNorTheInvestedAmount()
    {
        var history = InvestmentHistory.Calculate(
            Assets,
            Prices,
            [Transaction("2026-01-05", TransactionKind.Deposit, (Czk, 1000)), Buy("2026-01-05", 10, 1000), SpinOff(keeps: true)],
            new HashSet<Guid> { Portfolio },
            parts: [],
            from: null,
            Day("2026-03-10")).Selected;
        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Value, last.Invested), Is.EqualTo((1000m, 1000m)));
            Assert.That(history.Period.Profit, Is.Zero);
        }
    }

    [Test]
    public void TheTotalsOfAnEventAreSharedByThePiecesHeldAndAddUpExactly()
    {
        var parts = CorporateDistribution.Split(1, [1, 2]);

        Assert.That(parts, Is.EqualTo([0.3333333333m, 0.6666666667m]));
    }

    private static TaxLotSet Lots(HistoryTransaction[] transactions)
    {
        return TaxLots.Calculate(Assets, Prices, transactions, new Dictionary<Guid, Guid> { [Portfolio] = Account }, Day("2026-12-31"));
    }

    private static HistoryTransaction Buy(string day, decimal quantity, decimal paid)
    {
        return Transaction(day, TransactionKind.Buy, (Czk, -paid), (Old, quantity));
    }

    private static HistoryTransaction SpinOff(bool keeps)
    {
        var action = new CorporateAction(Guid.CreateVersion7(), CorporateEventKind.SpinOff, Old, New, FromQuantity: 0, ToQuantity: 2, CostShare: 0.2m, keeps);

        return Transaction("2026-03-10", TransactionKind.StockSplit, (New, 2)) with { Corporate = action };
    }

    private static HistoryTransaction Merger(decimal removed, decimal credited)
    {
        var action = new CorporateAction(Guid.CreateVersion7(), CorporateEventKind.Merger, Old, New, removed, credited, CostShare: 1, KeepsAcquisitionDay: true);

        return Transaction("2026-03-10", TransactionKind.StockSplit, (Old, -removed), (New, credited)) with { Corporate = action };
    }

    private static HistoryTransaction Transaction(string day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            Portfolio,
            Day(day),
            kind,
            TransferOutTransactionId: null,
            Confirmed: false,
            entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity)).ToArray());
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }
}
