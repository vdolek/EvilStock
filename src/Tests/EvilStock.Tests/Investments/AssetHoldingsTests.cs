using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AssetHoldingsTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid SameFund = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Main = Guid.CreateVersion7();

    private static readonly Guid Other = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Fund, AssetKind.Fund, Czk, "FUND GY", "IE0000000001"),
        new(SameFund, AssetKind.Stock, Czk, "FUND_EQ", "IE0000000001", "Example Fund"),
        new(Coin, AssetKind.Crypto, Czk, "COIN"),
    ];

    [Test]
    public void ASaleRealizesItsProceedsLessTheAverageCostAndTheRestStaysUnrealized()
    {
        var set = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 150), Price(Fund, "2026-01-09", 160)],
            [Buy(Main, "2026-01-05", Fund, 10, 1000), Buy(Main, "2026-01-06", Fund, 10, 1200), Sell(Main, "2026-01-08", Fund, 5, 800)],
            [Main],
            from: "2026-01-08",
            to: "2026-01-09");
        var fund = set.Assets.Single(static holding => holding.Asset.Kind == AssetKind.Fund);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fund.Key, Is.EqualTo("isin-IE0000000001"));
            Assert.That(fund.Quantity, Is.EqualTo(15m));
            Assert.That(fund.AverageCost, Is.EqualTo(110m), "the weighted average of both buys");
            Assert.That(fund.Realized, Is.EqualTo(800m - 550m), "the proceeds less the cost of the pieces sold");
            Assert.That(fund.Unrealized, Is.EqualTo((15 * 160m) - 1650m));
            Assert.That(fund.Profit, Is.EqualTo((15 * 160m) - 1650m - ((20 * 150m) - 2200m) + 250m), "the change of the unrealized profit within the range and the realized one");
            Assert.That(fund.TotalProfit, Is.EqualTo((15 * 160m) - 1650m + 250m));
        }
    }

    [Test]
    public void TheSameIsinInTwoPortfoliosIsOneAssetWithBoth()
    {
        var set = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(SameFund, "2026-01-05", 100)],
            [Buy(Main, "2026-01-05", Fund, 1, 90), Buy(Other, "2026-01-05", SameFund, 3, 330)],
            [Main, Other],
            from: null,
            to: "2026-01-05");
        var fund = set.Assets.Single(static holding => holding.Asset.Kind != AssetKind.Currency);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fund.Asset.Name, Is.EqualTo("Example Fund"), "the joined asset takes the name one of them has");
            Assert.That(fund.Quantity, Is.EqualTo(4m));
            Assert.That(fund.AverageCost, Is.EqualTo(105m));
            Assert.That(fund.Portfolios.Select(static holding => (holding.PortfolioId, holding.Quantity)), Is.EquivalentTo([(Main, 1m), (Other, 3m)]));
        }
    }

    [Test]
    public void ADividendIsIncomeOfItsAssetAlsoInAPortfolioThatNeverHeldIt()
    {
        var dividend = Transaction(Other, "2026-01-06", TransactionKind.Dividend, (Czk, 12)) with { SubjectAssetId = Fund };
        var interest = Transaction(Main, "2026-01-06", TransactionKind.Interest, (Czk, 3));

        var set = Calculate([Price(Fund, "2026-01-05", 100)], [Buy(Main, "2026-01-05", Fund, 1, 100), dividend, interest], [Main, Other], from: null, to: "2026-01-06");
        var fund = set.Assets.Single(static holding => holding.Asset.Id == Fund);
        var cash = set.Assets.Single(static holding => holding.Asset.Id == Czk);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fund.Income, Is.EqualTo(12m));
            Assert.That(fund.Portfolios.Single(static holding => holding.PortfolioId == Other).Quantity, Is.Zero);
            Assert.That(cash.Income, Is.EqualTo(3m), "interest is income of its currency");
            Assert.That(cash.Unrealized, Is.Null, "cash has no cost");
        }
    }

    [Test]
    public void APairedTransferMovesTheCostAndCoinsLeavingTheRecordsRealizeAtTheirValueOfTheDay()
    {
        var transferOut = Transaction(Main, "2026-01-06", TransactionKind.TransferOut, (Coin, -2));
        var transferIn = Transaction(Other, "2026-01-06", TransactionKind.TransferIn, (Coin, 2)) with { TransferOutTransactionId = transferOut.Id };

        var set = Calculate(
            [Price(Coin, "2026-01-05", 100), Price(Coin, "2026-01-07", 200)],
            [Buy(Main, "2026-01-05", Coin, 2, 200), transferOut, transferIn, Transaction(Other, "2026-01-07", TransactionKind.TransferOut, (Coin, -1))],
            [Main, Other],
            from: null,
            to: "2026-01-07");
        var coin = set.Assets.Single(static holding => holding.Asset.Id == Coin);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(coin.Key, Is.EqualTo("crypto-COIN"));
            Assert.That(coin.Portfolios.Select(static holding => (holding.PortfolioId, holding.Quantity, holding.Cost, holding.Realized)), Is.EquivalentTo([(Main, 0m, 0m, 0m), (Other, 1m, 100m, 200m - 100m)]));
        }
    }

    [Test]
    public void ARangeAfterTheSelectionsFirstDayTakesATransferAcrossItAtTheValueOfItsDay()
    {
        var transferOut = Transaction(Other, "2026-01-07", TransactionKind.TransferOut, (Fund, -10), (Czk, -500));
        var transferIn = Transaction(Main, "2026-01-07", TransactionKind.TransferIn, (Fund, 10), (Czk, 500)) with { TransferOutTransactionId = transferOut.Id };
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 150), Price(Fund, "2026-01-09", 160)];
        HistoryTransaction[] transactions =
        [
            Transaction(Other, "2026-01-05", TransactionKind.Deposit, (Czk, 1500)),
            Buy(Other, "2026-01-05", Fund, 10, 1000),
            Transaction(Main, "2026-01-05", TransactionKind.Deposit, (Czk, 50)),
            transferOut,
            transferIn,
        ];

        decimal? Profit(Guid portfolioId, Guid assetId, string? from)
        {
            return Calculate(prices, transactions, [portfolioId], from, "2026-01-09").Assets.Single(holding => holding.Asset.Id == assetId).Profit;
        }

        var days = AssetHistory.Calculate(Assets, prices, transactions, new HashSet<Guid> { Main }, "isin-IE0000000001", new DateOnly(2026, 1, 6), new DateOnly(2026, 1, 9));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Profit(Main, Fund, "2026-01-06"), Is.EqualTo(10m * (160 - 150)), "the transfer in counts at the value of its day");
            Assert.That(Profit(Other, Fund, "2026-01-06"), Is.EqualTo(10m * (150 - 100)), "the transfer out counts at the value of its day");
            Assert.That(Profit(Main, Fund, from: null), Is.EqualTo(10m * (160 - 100)), "a range from the selection's first day keeps the cost");
            Assert.That(Profit(Main, Czk, "2026-01-06"), Is.Zero, "cash carries no profit");
            Assert.That(days.Days[^1].Profit, Is.EqualTo(days.Holding!.Profit), "the days end at the asset's profit");
        }
    }

    [Test]
    public void AnAssetSoldBeforeTheRangeIsLeftOut()
    {
        var set = Calculate(
            [Price(Fund, "2026-01-05", 100)],
            [Buy(Main, "2026-01-05", Fund, 1, 100), Sell(Main, "2026-01-06", Fund, 1, 100), Transaction(Main, "2026-01-08", TransactionKind.Deposit, (Czk, 5))],
            [Main],
            from: "2026-01-07",
            to: "2026-01-08");

        Assert.That(set.Assets.Select(static holding => holding.Asset.Id), Is.EqualTo([Czk]));
    }

    private static AssetHoldingSet Calculate(HistoryPrice[] prices, HistoryTransaction[] transactions, Guid[] portfolioIds, string? from, string to)
    {
        var fromDay = from is null ? (DateOnly?)null : DateOnly.Parse(from, CultureInfo.InvariantCulture);

        return AssetHoldings.Calculate(Assets, prices, transactions, portfolioIds.ToHashSet(), fromDay, DateOnly.Parse(to, CultureInfo.InvariantCulture));
    }

    private static HistoryPrice Price(Guid assetId, string day, decimal close)
    {
        return new HistoryPrice(assetId, DateOnly.Parse(day, CultureInfo.InvariantCulture), close);
    }

    private static HistoryTransaction Transaction(Guid portfolioId, string day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            portfolioId,
            DateOnly.Parse(day, CultureInfo.InvariantCulture),
            kind,
            TransferOutTransactionId: null,
            Confirmed: false,
            entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity)).ToArray());
    }

    private static HistoryTransaction Buy(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal paid)
    {
        return Transaction(portfolioId, day, TransactionKind.Buy, (Czk, -paid), (assetId, quantity));
    }

    private static HistoryTransaction Sell(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal received)
    {
        return Transaction(portfolioId, day, TransactionKind.Sell, (assetId, -quantity), (Czk, received));
    }
}
