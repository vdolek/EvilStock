using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Incomes;

public class IncomeTests
{
    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Usd = Guid.CreateVersion7();

    private static readonly Guid Eur = Guid.CreateVersion7();

    private static readonly Guid Stock = Guid.CreateVersion7();

    private static readonly Guid SameStock = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Unpriced = Guid.CreateVersion7();

    private static readonly Guid Main = Guid.CreateVersion7();

    private static readonly Guid Second = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Usd, AssetKind.Currency, Czk, "USD"),
        new(Eur, AssetKind.Currency, Czk, "EUR"),
        new(Stock, AssetKind.Stock, Usd, "STOCK", "US0000000001", "Stock Inc"),
        new(SameStock, AssetKind.Stock, Usd, "STOCK_US_EQ", "US0000000001"),
        new(Coin, AssetKind.Crypto, Usd, "COIN"),
        new(Unpriced, AssetKind.Crypto, Usd, "NOPRICE"),
    ];

    private static readonly HistoryPrice[] Prices =
    [
        Price(Usd, "2024-01-01", 20), Price(Eur, "2024-01-01", 25), Price(Stock, "2024-01-01", 100), Price(SameStock, "2024-01-01", 100),
        Price(Coin, "2024-01-01", 10), Price(Coin, "2026-03-10", 11),
    ];

    [Test]
    public void ADividendCountsAtTheRateOfItsDayAndAReturnOfCapitalOrAnotherRewardDoesNot()
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            Dividend(Main, "2026-03-10", (Usd, 2)),
            Transaction(Main, "2026-03-11", TransactionKind.CapitalReturn, (Usd, 3)) with { SubjectAssetId = Stock },
            Transaction(Main, "2026-03-12", TransactionKind.Reward, (Coin, 1)),
        ];

        var income = Calculate(transactions, from: null, Day("2026-03-31"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.Net, Is.EqualTo(40m));
            Assert.That(income.Rows.Select(static row => (row.Kind, row.AssetKey, row.Net)), Is.EqualTo([(IncomeKind.Dividend, (string?)"isin-US0000000001", 40m)]));
            Assert.That(income.Rows[0].Asset?.Name, Is.EqualTo("Stock Inc"), "a row names its asset by the first with a name");
        }
    }

    [Test]
    public void AStakingRewardCountsAtThePriceOfItsDayAndOneWithoutAPriceIsZero()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-03-10", TransactionKind.StakingReward, (Coin, 2)),
            Transaction(Main, "2026-03-11", TransactionKind.StakingReward, (Unpriced, 5)),
        ];

        var income = Calculate(transactions, from: null, Day("2026-03-31"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.Net, Is.EqualTo(2 * 11 * 20m));
            Assert.That(income.RewardsWithoutPrice, Is.EqualTo(1));
        }
    }

    [Test]
    public void InterestHasARowForEachCurrency()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-03-10", TransactionKind.Interest, (Czk, 10)),
            Transaction(Main, "2026-03-11", TransactionKind.Interest, (Eur, 1)),
            Transaction(Main, "2026-03-12", TransactionKind.Interest, (Czk, 5)),
        ];

        var rows = Calculate(transactions, from: null, Day("2026-03-31")).Rows;

        Assert.That(rows.Select(static row => (row.AssetKey, row.Net, row.Payouts)), Is.EqualTo([((string?)"currency-EUR", 25m, 1), ("currency-CZK", 15m, 2)]));
    }

    [TestCase("2", true, "10", TestName = "A gross in the currency of the cash")]
    [TestCase("40", false, "10", TestName = "A gross in another currency")]
    [TestCase("49.8", false, "0", TestName = "A difference within the tolerance is the exchange")]
    [TestCase("52", false, "0", TestName = "A negative difference is the exchange")]
    public void TheTaxWithheldIsTheGrossOfTwoAndAHalfDollarsMinusTheNetInKoruna(string net, bool dollars, string tax)
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            Dividend(Main, "2026-03-10", (dollars ? Usd : Czk, decimal.Parse(net, CultureInfo.InvariantCulture))) with { GrossAmount = 2.5m, GrossAssetId = Usd },
        ];

        Assert.That(Calculate(transactions, from: null, Day("2026-03-31")).WithheldTax, Is.EqualTo(decimal.Parse(tax, CultureInfo.InvariantCulture)));
    }

    [Test]
    public void ACorrectionOfTheTaxLowersTheTaxAndHasARowWithoutAnAsset()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-03-10", TransactionKind.Dividend, (Czk, 5)) with { GrossAmount = 0, GrossAssetId = Czk },
        ];

        var income = Calculate(transactions, from: null, Day("2026-03-31"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.WithheldTax, Is.EqualTo(-5m));
            Assert.That(income.Rows.Select(static row => (row.Key, row.AssetKey)), Is.EqualTo([("Dividend", (string?)null)]));
        }
    }

    [Test]
    public void TheRangeCutsItsFirstAndLastMonthAndCountsThemByTheirDays()
    {
        HistoryTransaction[] transactions = [Transaction(Main, "2026-01-01", TransactionKind.Deposit, (Czk, 100))];

        var income = Calculate(transactions, Day("2026-01-16"), Day("2026-03-15"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.Months.Select(static month => (month.From, month.To)), Is.EqualTo([(Day("2026-01-16"), Day("2026-01-31")), (Day("2026-02-01"), Day("2026-02-28")), (Day("2026-03-01"), Day("2026-03-15"))]));
            Assert.That(income.MonthCount, Is.EqualTo(2m), "16 and 15 days of two months of 31 days make one month");
        }
    }

    [Test]
    public void AMonthHasAnAverageOnceItIsOverAndTheSelectionExistedElevenMonthsBefore()
    {
        var transactions = Enumerable.Range(0, 15)
            .Select(static month => Transaction(Main, new DateOnly(2025, 1, 10).AddMonths(month), TransactionKind.Interest, (Czk, 12)))
            .Prepend(Transaction(Main, Day("2025-01-01"), TransactionKind.Deposit, (Czk, 100)))
            .ToArray();

        var averages = Calculate(transactions, Day("2025-11-01"), Day("2026-03-15")).Months.Select(static month => month.Average);

        Assert.That(averages, Is.EqualTo(new decimal?[] { null, 12, 12, 12, null }), "November 2025 lacks December 2024, March 2026 is not over");
    }

    [Test]
    public void TheLastYearChangesAgainstTheYearBeforeAndYieldsOnTheAverageValue()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, Day("2024-01-01"), TransactionKind.Deposit, (Czk, 1000)),
            Transaction(Main, Day("2024-06-15"), TransactionKind.Interest, (Czk, 10)),
            Transaction(Main, Day("2025-06-15"), TransactionKind.Interest, (Czk, 20)),
        ];

        var income = Calculate(transactions, from: null, Day("2025-12-31"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.LastYear, Is.EqualTo(20m));
            Assert.That(income.YearChange, Is.EqualTo(1m));
            Assert.That(income.Yield, Is.EqualTo(20m / (((1010m * 165) + (1030m * 200)) / 365)));
        }
    }

    [Test]
    public void AYoungSelectionHasNoYieldAndNoYearChange()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, Day("2025-06-01"), TransactionKind.Deposit, (Czk, 1000)),
            Transaction(Main, Day("2025-06-15"), TransactionKind.Interest, (Czk, 20)),
        ];

        var income = Calculate(transactions, from: null, Day("2025-12-31"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.Yield, Is.Null);
            Assert.That(income.YearChange, Is.Null);
        }
    }

    [Test]
    public void OneIsinInTwoPortfoliosIsOneRowAndAPayoutSplitBetweenThemIsOne()
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            .. Bought(Second, "2026-01-05", 10, SameStock),
            Dividend(Main, "2026-03-10", (Usd, 1)),
            Dividend(Second, "2026-03-10", (Usd, 1)) with { SubjectAssetId = SameStock },
        ];

        var rows = Calculate(transactions, from: null, Day("2026-03-31"), Main, Second).Rows;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows, Has.Count.EqualTo(1));
            Assert.That(rows[0].PortfolioIds, Is.EquivalentTo([Main, Second]));
            Assert.That(rows[0].Payouts, Is.EqualTo(1), "a payout split between Pies is one payout");
            Assert.That(rows[0].YieldOnCost, Is.EqualTo(40m / 40000), "the income of the year divided by the cost of the pieces held");
        }
    }

    [Test]
    public void APieCountsTheDividendItPassesOnToTheCashPortfolio()
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            Dividend(Main, "2026-03-10", (Usd, 2)),
            .. Transfer(Main, Second, "2026-03-10", Usd, 2),
        ];

        Assert.That(Calculate(transactions, from: null, Day("2026-03-31")).Net, Is.EqualTo(40m));
    }

    [Test]
    public void TheForecastPaysTheDividendPerPieceOnThePiecesHeldTodayInTheSameMonth()
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            Dividend(Main, "2026-03-10", (Usd, 2)),
            .. Bought(Main, "2026-06-01", 5),
        ];

        var income = Calculate(transactions, from: null, Day("2026-12-18"));
        var march = income.Months.Single(static month => month is { Forecast: true, From.Month: 3 });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(march.Dividends, Is.EqualTo(4 * 15m));
            Assert.That(income.Forecast, Is.EqualTo(60m));
            Assert.That(income.Rows[0].Forecast, Is.EqualTo(60m));
            Assert.That(income.Months.Count(static month => month.Forecast), Is.EqualTo(12));
        }
    }

    [Test]
    public void TheForecastLeavesOutASoldAssetAndCountsASplitSinceThePayout()
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            .. Bought(Second, "2026-01-05", 10, SameStock),
            Dividend(Main, "2026-03-10", (Usd, 2)),
            Dividend(Second, "2026-03-10", (Usd, 2)) with { SubjectAssetId = SameStock },
            Transaction(Main, "2026-08-01", TransactionKind.StockSplit, (Stock, 10)),
            Transaction(Second, "2026-09-01", TransactionKind.Sell, (SameStock, -10), (Usd, 10)),
        ];

        var main = Calculate(transactions, from: null, Day("2026-12-18"), Main);
        var second = Calculate(transactions, from: null, Day("2026-12-18"), Second);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(main.Forecast, Is.EqualTo(40m), "two pieces after the split earn what one did");
            Assert.That(second.Forecast, Is.Zero);
        }
    }

    [Test]
    public void ASplitOfSeveralPortfoliosOnADayOfTradesCountsOnce()
    {
        HistoryTransaction[] transactions =
        [
            .. Bought(Main, "2026-01-05", 10),
            .. Bought(Second, "2026-01-05", 10),
            Dividend(Main, "2026-03-10", (Usd, 2)),
            Dividend(Second, "2026-03-10", (Usd, 2)),
            Transaction(Main, "2026-08-01", TransactionKind.StockSplit, (Stock, 10)),
            Transaction(Second, "2026-08-01", TransactionKind.StockSplit, (Stock, 10)),
            .. Bought(Main, "2026-08-01", 4),
        ];

        var income = Calculate(transactions, from: null, Day("2026-12-18"), Main, Second);

        Assert.That(income.Forecast, Is.EqualTo(88m), "a payout per piece halves with a 2:1 split and repeats for 44 pieces");
    }

    [Test]
    public void TheMonthOfTodayCountsFromThisYearOnceItPaid()
    {
        HistoryTransaction[] lastYear = [.. Bought(Main, "2025-01-05", 10), Dividend(Main, "2025-12-20", (Usd, 1))];

        HistoryTransaction[] both = [.. lastYear, Dividend(Main, "2026-12-05", (Usd, 2))];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Calculate(lastYear, from: null, Day("2026-12-18")).Forecast, Is.EqualTo(20m));
            Assert.That(Calculate(both, from: null, Day("2026-12-18")).Forecast, Is.EqualTo(40m));
        }
    }

    [Test]
    public void TheForecastRepeatsTheInterestOfTheLastWholeMonthAndTheStakingOfThreeMonths()
    {
        HistoryTransaction[] transactions =
        [
            Transaction(Main, "2026-10-10", TransactionKind.Interest, (Czk, 100)),
            Transaction(Main, "2026-11-10", TransactionKind.Interest, (Czk, 10)),
            Transaction(Main, "2026-11-20", TransactionKind.Interest, (Czk, 5)),
            Transaction(Main, "2026-12-10", TransactionKind.Interest, (Czk, 1000)),
            Transaction(Main, "2026-09-10", TransactionKind.StakingReward, (Coin, 1)),
            Transaction(Main, "2026-10-10", TransactionKind.StakingReward, (Coin, 1)),
            Transaction(Main, "2026-11-10", TransactionKind.StakingReward, (Coin, 1)),
        ];

        var months = Calculate(transactions, from: null, Day("2026-12-18")).Months.Where(static month => month.Forecast).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(months.Select(static month => month.Interest), Is.All.EqualTo(15m));
            Assert.That(months.Select(static month => month.Staking), Is.All.EqualTo(220m));
        }
    }

    [Test]
    public void ARangeNotEndingTodayHasNoForecast()
    {
        HistoryTransaction[] transactions = [.. Bought(Main, "2026-01-05", 10), Dividend(Main, "2026-03-10", (Usd, 2))];

        var income = Calculate(transactions, from: null, Day("2026-11-30"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(income.Forecast, Is.Null);
            Assert.That(income.Months, Has.None.Matches<IncomeMonth>(static month => month!.Forecast));
        }
    }

    private static IncomeSet Calculate(HistoryTransaction[] transactions, DateOnly? from, DateOnly to, params Guid[] portfolioIds)
    {
        var selected = portfolioIds.Length == 0 ? [Main] : portfolioIds;

        return Income.Calculate(Assets, Prices, transactions, selected.ToHashSet(), from, to, Day("2026-12-18"));
    }

    private static HistoryTransaction[] Bought(Guid portfolioId, string day, decimal pieces, Guid? stock = null)
    {
        return
        [
            Transaction(portfolioId, day, TransactionKind.Deposit, (Usd, pieces * 100)),
            Transaction(portfolioId, day, TransactionKind.Buy, (Usd, -pieces * 100), (stock ?? Stock, pieces)),
        ];
    }

    private static HistoryTransaction Dividend(Guid portfolioId, string day, (Guid AssetId, decimal Quantity) cash)
    {
        return Transaction(portfolioId, day, TransactionKind.Dividend, cash) with { SubjectAssetId = Stock };
    }

    private static List<HistoryTransaction> Transfer(Guid fromPortfolioId, Guid toPortfolioId, string day, Guid assetId, decimal quantity)
    {
        var transferOut = Transaction(fromPortfolioId, day, TransactionKind.TransferOut, (assetId, -quantity));
        var transferIn = Transaction(toPortfolioId, day, TransactionKind.TransferIn, (assetId, quantity)) with { TransferOutTransactionId = transferOut.Id };

        return [transferOut, transferIn];
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static HistoryPrice Price(Guid assetId, string day, decimal close)
    {
        return new HistoryPrice(assetId, Day(day), close);
    }

    private static HistoryTransaction Transaction(Guid portfolioId, string day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return Transaction(portfolioId, Day(day), kind, entries);
    }

    private static HistoryTransaction Transaction(Guid portfolioId, DateOnly day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new HistoryTransaction(
            Guid.CreateVersion7(),
            portfolioId,
            day,
            kind,
            TransferOutTransactionId: null,
            Confirmed: false,
            entries.Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity)).ToArray());
    }
}
