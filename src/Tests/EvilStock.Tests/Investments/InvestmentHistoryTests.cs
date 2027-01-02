using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class InvestmentHistoryTests
{
    private const double Tolerance = 1e-9;

    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Eur = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid EuroFund = Guid.CreateVersion7();

    private static readonly Guid Coin = Guid.CreateVersion7();

    private static readonly Guid Token = Guid.CreateVersion7();

    private static readonly Guid Source = Guid.CreateVersion7();

    private static readonly Guid Target = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Eur, AssetKind.Currency, Czk, "EUR"),
        new(Fund, AssetKind.Fund, Czk, "FUND"),
        new(EuroFund, AssetKind.Fund, Eur, "EUROFUND"),
        new(Coin, AssetKind.Crypto, Czk, "COIN"),
        new(Token, AssetKind.Crypto, Czk, "TOKEN"),
    ];

    [Test]
    public void AWeekendHasFridaysPrice()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-08", 100), Price(Fund, "2026-01-09", 110)],
            Bought(Source, "2026-01-08", 10, 100).ToArray(),
            [Source],
            "2026-01-08",
            "2026-01-11");

        Assert.That(history.Days.Select(static day => day.Value), Is.EqualTo([1000m, 1100m, 1100m, 1100m]));
    }

    [Test]
    public void AnAssetWithoutPriceCountsZeroAndIsReported()
    {
        var history = Calculate(
            [],
            [Deposit(Source, "2026-01-05", 400), Transaction(Source, "2026-01-05", TransactionKind.TransferIn, (Fund, 10))],
            [Source],
            from: null,
            to: "2026-01-05");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days.Single().Value, Is.EqualTo(400m), "only the cash has a price");
            Assert.That(history.AssetsWithoutPrice, Is.EqualTo([Fund]));
            Assert.That(history.Period.TimeWeightedReturn, Is.Zero, "a day valued without a price has no return");
        }
    }

    [Test]
    public void ATradePricesItsDayWhereTheSourceHasNone()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 90)],
            [.. Bought(Source, "2026-01-05", 10, 120), Buy(Source, "2026-01-06", Fund, 1, 95), Buy(Source, "2026-01-07", Fund, 1, 130), Buy(Source, "2026-01-07", Fund, 1, 110)],
            [Source],
            from: null,
            to: "2026-01-08");

        Assert.That(history.Days.Select(static day => day.Value), Is.EqualTo([1000m, 990m - 95m, 1560m - 95m - 240m, 1560m - 95m - 240m]), "the source wins on its days, the trades of a day fill the others");
    }

    [Test]
    public void PricesOutOfDayOrderValueTheirDays()
    {
        var history = Calculate([Price(Fund, "2026-01-06", 110), Price(Fund, "2026-01-05", 100)], Bought(Source, "2026-01-05", 10, 100), [Source], from: null, to: "2026-01-06");

        Assert.That(history.Days.Select(static day => day.Value), Is.EqualTo([1000m, 1100m]));
    }

    [Test]
    public void TheFirstPriceOfAHoldingIsNoReturn()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-06", 100), Price(Fund, "2026-01-07", 110)],
            Bought(Source, "2026-01-05", 10, 100).ToArray(),
            [Source],
            from: null,
            to: "2026-01-07");

        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(0.1).Within(Tolerance), "only the move between two priced days counts");
    }

    [Test]
    public void ATransferWithinTheSelectionOverSeveralDaysIsNeverInTransit()
    {
        var transferOut = Transaction(Source, "2026-01-06", TransactionKind.TransferOut, (Czk, -1000));
        var transferIn = Transaction(Target, "2026-01-08", TransactionKind.TransferIn, (Czk, 1000)) with { TransferOutTransactionId = transferOut.Id };

        var history = Calculate(
            [],
            [Deposit(Source, "2026-01-05", 1000), transferOut, transferIn],
            [Source, Target],
            from: "2026-01-07",
            to: "2026-01-08");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days.Select(static day => day.Value), Is.EqualTo([1000m, 1000m]));
            Assert.That(history.Period.Profit, Is.Zero);
        }
    }

    [Test]
    public void ATransferWhoseLaterSideFallsAfterTheLastDayStaysATransfer()
    {
        var transferOut = Transaction(Source, "2026-01-06", TransactionKind.TransferOut, (Czk, -1000));
        var transferIn = Transaction(Target, "2026-01-08", TransactionKind.TransferIn, (Czk, 1000)) with { TransferOutTransactionId = transferOut.Id };
        HistoryTransaction[] transactions = [Deposit(Source, "2026-01-05", 1000), transferOut, transferIn];

        var cut = Calculate([], transactions, [Source], from: null, to: "2026-01-07");
        var whole = Calculate([], transactions, [Source], from: null, to: "2026-01-08");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cut.UnpairedTransfers, Is.Empty);
            Assert.That(cut.Days, Is.EqualTo(whole.Days.Take(cut.Days.Count)), "a past day does not depend on the last day");
        }
    }

    [Test]
    public void ADayEndingBelowZeroHasNoReturn()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 50), Price(Fund, "2026-01-06", 50)],
            [Deposit(Source, "2026-01-05", 1000), Buy(Source, "2026-01-06", Fund, 10, 2000)],
            [Source],
            from: null,
            to: "2027-01-10");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days[1].Value, Is.Negative);
            Assert.That(history.Period.TimeWeightedReturnAnnual, Is.Not.NaN, "a negative day factor would make the annual return undefined");
        }
    }

    [Test]
    public void AnAssetPassedOnTheDayItArrivesKeepsItsCost()
    {
        var third = Guid.CreateVersion7();

        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110)],
            [.. Bought(Source, "2026-01-05", 10, 100), .. Transfer("2026-01-06", Fund, 10, Target, third), .. Transfer("2026-01-06", Fund, 10)],
            [third],
            from: null,
            to: "2026-01-06");

        Assert.That(history.Days[^1].Invested, Is.EqualTo(1000m));
    }

    [Test]
    public void AnUnpairedTransferInPassedOnTheSameDayKeepsItsCost()
    {
        HistoryPrice[] prices = [Price(Coin, "2026-01-05", 1000), Price(Coin, "2026-01-06", 2000)];
        HistoryTransaction[] transactions = [.. Transfer("2026-01-05", Coin, 1), Transaction(Source, "2026-01-05", TransactionKind.TransferIn, (Coin, 1))];

        var target = Calculate(prices, transactions, [Target], from: null, to: "2026-01-06").Days[^1];
        var source = Calculate(prices, transactions, [Source], from: null, to: "2026-01-06").Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(target.Invested, Is.EqualTo(1000m), "the transfer brings the cost of the day the coin arrived");
            Assert.That((source.Deposits, source.Invested), Is.EqualTo((1000m, 0m)), "the coin is a deposit whose cost leaves with the transfer out");
        }
    }

    [Test]
    public void OnlyTheUnpairedTransfersOfTheRangeAreCounted()
    {
        var history = Calculate(
            [],
            [Transaction(Target, "2026-01-05", TransactionKind.TransferIn, (Czk, 100)), Transaction(Target, "2026-01-07", TransactionKind.TransferIn, (Czk, 100))],
            [Target],
            "2026-01-06",
            "2026-01-07");

        Assert.That(history.UnpairedTransfers, Has.Count.EqualTo(1));
    }

    [Test]
    public void AFundWithoutQuoteHasNoPrice()
    {
        var orphan = Guid.CreateVersion7();

        var history = InvestmentHistory.Calculate(
            [.. Assets, new HistoryAsset(orphan, AssetKind.Fund, QuoteAssetId: null, "ORPHAN")],
            [],
            [Transaction(Source, "2026-01-05", TransactionKind.TransferIn, (orphan, 10))],
            new HashSet<Guid> { Source },
            parts: [],
            from: null,
            new DateOnly(2026, 1, 5)).Selected;

        Assert.That(history.AssetsWithoutPrice, Is.EqualTo([orphan]), "only the koruna has no quote and a price of one");
    }

    [Test]
    public void AFundInEurosIsValuedAtTheDaysRate()
    {
        var history = Calculate(
            [Price(Eur, "2026-01-05", 25), Price(EuroFund, "2026-01-05", 50), Price(Eur, "2026-01-06", 26), Price(EuroFund, "2026-01-06", 55)],
            [
                Deposit(Source, "2026-01-05", 2500),
                Transaction(Source, "2026-01-05", TransactionKind.CurrencyExchange, (Czk, -2500), (Eur, 100)),
                Transaction(Source, "2026-01-05", TransactionKind.Buy, (Eur, -100), (EuroFund, 2)),
            ],
            [Source],
            from: null,
            to: "2026-01-06");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days.Select(static day => day.Value), Is.EqualTo([2500m, 2860m]));
            Assert.That(history.Days[^1].Profit, Is.EqualTo(360m));
        }
    }

    [Test]
    public void NumbersWithTrailingZerosToTheDatabaseScaleGiveTheSameHistory()
    {
        HistoryPrice[] prices = [Price(Eur, "2026-01-05", 25.125m), Price(EuroFund, "2026-01-05", 50.3333m), Price(Eur, "2026-01-06", 25.875m), Price(EuroFund, "2026-01-06", 49.8765m)];
        HistoryTransaction[] transactions =
        [
            Deposit(Source, "2026-01-05", 2512.5m),
            Transaction(Source, "2026-01-05", TransactionKind.CurrencyExchange, (Czk, -2512.5m), (Eur, 100)),
            Transaction(Source, "2026-01-05", TransactionKind.Buy, (Eur, -100), (EuroFund, 1.9867m)),
            Transaction(Source, "2026-01-06", TransactionKind.Sell, (EuroFund, -0.6543m), (Eur, 32.63m)),
        ];

        var trimmed = Calculate(prices, transactions, [Source], from: null, to: "2026-01-07");
        var padded = Calculate(
            prices.Select(static price => price with { Close = Padded(price.Close) }).ToArray(),
            transactions.Select(static transaction => transaction with { Entries = transaction.Entries.Select(static entry => entry with { Quantity = Padded(entry.Quantity) }).ToArray() }).ToArray(),
            [Source],
            from: null,
            to: "2026-01-07");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(padded.Days, Is.EqualTo(trimmed.Days));
            Assert.That(padded.Period, Is.EqualTo(trimmed.Period));
            Assert.That(padded.Days.Select(static day => day.Value.Scale), Is.EqualTo(trimmed.Days.Select(static day => day.Value.Scale)), "the ledger drops the trailing zeros of the database's scale");
        }
    }

    [Test]
    public void APartialSaleKeepsTheProfitAndAWithdrawalLowersTheInvestedAmount()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 120)],
            [
                .. Bought(Source, "2026-01-05", 10, 100),
                Transaction(Source, "2026-01-06", TransactionKind.Sell, (Fund, -5), (Czk, 600)),
                Withdrawal(Source, "2026-01-07", 600),
            ],
            [Source],
            from: null,
            to: "2026-01-07");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days[1].Value, Is.EqualTo(1200m));
            Assert.That((last.Value, last.Deposits, last.Withdrawals, last.Invested, last.Profit), Is.EqualTo((600m, 1000m, 600m, 400m, 200m)));
        }
    }

    [TestCase("2", 50)]
    [TestCase("0.5", 200)]
    public void ASplitAndInterestLeaveTheInvestedAmountAndASplitLeavesTheReturn(decimal ratio, decimal closeAfter)
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", closeAfter)],
            [
                .. Bought(Source, "2026-01-05", 10, 100),
                Transaction(Source, "2026-01-06", TransactionKind.StockSplit, (Fund, (10 * ratio) - 10)),
                Transaction(Source, "2026-01-06", TransactionKind.Interest, (Czk, 30)),
            ],
            [Source],
            from: null,
            to: "2026-01-06");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Value, last.Deposits, last.Invested, last.Profit), Is.EqualTo((1030m, 1000m, 1000m, 30m)));
            Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(0.03).Within(Tolerance), "only the interest is a return");
        }
    }

    [Test]
    public void ARewardAddsPiecesWithoutCostOrFlow()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100)],
            [
                .. Bought(Source, "2026-01-05", 10, 100),
                Transaction(Source, "2026-01-06", TransactionKind.Reward, (Fund, 1)),
            ],
            [Source],
            from: null,
            to: "2026-01-06");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Value, last.Deposits, last.Invested, last.Profit), Is.EqualTo((1100m, 1000m, 1000m, 100m)));
            Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(0.1).Within(Tolerance), "a reward is a return");
        }
    }

    [Test]
    public void AVestingOnAWeekendIsADepositAtTheLastKnownPrice()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-09", 100), Price(Fund, "2026-01-12", 110)],
            [Transaction(Source, "2026-01-10", TransactionKind.Vesting, (Fund, 10))],
            [Source],
            from: null,
            to: "2026-01-12");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days[0].Deposits, Is.EqualTo(1000m), "Friday's close prices the Saturday vesting");
            Assert.That((last.Value, last.Deposits, last.Invested, last.Profit), Is.EqualTo((1100m, 1000m, 1000m, 100m)));
        }
    }

    [Test]
    public void AnExchangeListedBeforeTheBuyOfItsDayPassesOnTheCostWithoutFlow()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Coin, "2026-01-05", 300), Price(Coin, "2026-01-06", 360)];
        HistoryTransaction[] transactions =
        [
            Transaction(Source, "2026-01-05", TransactionKind.Exchange, (Coin, 5), (Fund, -10)),
            .. Bought(Source, "2026-01-05", 10, 100),
            .. Transfer("2026-01-06", Coin, 5),
        ];

        var source = Calculate(prices, transactions, [Source], from: null, to: "2026-01-05").Days[^1];
        var target = Calculate(prices, transactions, [Target], from: null, to: "2026-01-06").Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((source.Value, source.Deposits, source.Invested, source.Profit), Is.EqualTo((1500m, 1000m, 1000m, 500m)), "an exchange is no flow");
            Assert.That((target.Value, target.Invested), Is.EqualTo((1800m, 1000m)), "the coins carry the cost of the fund given for them");
        }
    }

    [Test]
    public void ATransferWithinTheSelectionChangesNothing()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110)],
            [.. Bought(Source, "2026-01-05", 10, 100), .. Transfer("2026-01-06", Fund, 10)],
            [Source, Target],
            from: null,
            to: "2026-01-06");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Value, last.Deposits, last.Invested, last.Profit), Is.EqualTo((1100m, 1000m, 1000m, 100m)));
            Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(0.1).Within(Tolerance));
            Assert.That(history.UnpairedTransfers, Is.Empty);
        }
    }

    [Test]
    public void ATransferAcrossTheBoundaryCarriesTheCostAndLeavesTheEarnedProfitBehind()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110)];
        HistoryTransaction[] transactions =
        [
            .. Bought(Source, "2026-01-05", 10, 100),
            Transaction(Source, "2026-01-05", TransactionKind.Dividend, (Czk, 50)),
            .. Transfer("2026-01-06", Fund, 10),
        ];

        var source = Calculate(prices, transactions, [Source], from: null, "2026-01-06");
        var target = Calculate(prices, transactions, [Target], from: null, "2026-01-06");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((source.Days[^1].Value, source.Days[^1].Invested, source.Days[^1].Profit), Is.EqualTo((50m, 0m, 50m)), "the dividend stays with the source");
            Assert.That((target.Days[^1].Value, target.Days[^1].Invested, target.Days[^1].Profit), Is.EqualTo((1100m, 1000m, 100m)), "the gain since the purchase moves along");
            Assert.That(target.Days[^1].Deposits, Is.Zero, "a transfer is no deposit");
            Assert.That(target.Period.TimeWeightedReturn, Is.Zero.Within(Tolerance), "the transfer at the day's value is no return");
            Assert.That(source.Period.TimeWeightedReturn, Is.EqualTo(0.15).Within(Tolerance), "the source earned the dividend and the gain up to the transfer");
        }
    }

    [Test]
    public void APeriodCountsATransferAcrossTheSelectionAtTheDaysValueAndFromTheStartAtItsCost()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 150)];
        HistoryTransaction[] transactions = [.. Bought(Source, "2026-01-05", 10, 100), Deposit(Target, "2026-01-05", 100), .. Transfer("2026-01-08", Fund, 10)];

        var source = Calculate(prices, transactions, [Source], "2026-01-08", "2026-01-09");
        var target = Calculate(prices, transactions, [Target], "2026-01-08", "2026-01-09");
        var targetFromStart = Calculate(prices, transactions, [Target], "2026-01-01", "2026-01-09");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(source.Period.Profit, Is.Zero, "the gain before the period is not the source's loss in it");
            Assert.That(target.Period.Profit, Is.Zero, "the gain before the period is not the target's profit in it");
            Assert.That(target.Days.Select(static day => day.PeriodProfit), Is.All.Zero);
            Assert.That(targetFromStart.Period.Profit, Is.EqualTo(500m), "from the selection's first transaction the profit is the total");
            Assert.That(targetFromStart.Days[^1].PeriodProfit, Is.EqualTo(500m));
        }
    }

    [Test]
    public void APeriodCountsATransferAcrossTheSelectionWithoutAPriceAtItsCost()
    {
        HistoryPrice[] prices = [Price(Coin, "2026-01-09", 150)];
        HistoryTransaction[] transactions =
        [
            Deposit(Target, "2026-01-05", 100),
            Deposit(Source, "2026-01-05", 1000),
            Transaction(Source, "2026-01-05", TransactionKind.Buy, (Czk, -1000), (Coin, 10)),
            .. Transfer("2026-01-08", Coin, 10),
        ];

        var target = Calculate(prices, transactions, [Target], "2026-01-07", "2026-01-09");

        Assert.That(target.Period.Profit, Is.EqualTo(500m), "a transfer without a price comes in at its cost, not at zero");
    }

    [Test]
    public void APeriodCountsOnlyTheAssetWithoutAPriceOfATransferAtItsCost()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 150), Price(Coin, "2026-01-09", 150)];
        var transferOut = Transaction(Source, "2026-01-08", TransactionKind.TransferOut, (Fund, -10), (Coin, -10));
        HistoryTransaction[] transactions =
        [
            Deposit(Target, "2026-01-05", 100),
            .. Bought(Source, "2026-01-05", 10, 100),
            Deposit(Source, "2026-01-05", 1000),
            Transaction(Source, "2026-01-05", TransactionKind.Buy, (Czk, -1000), (Coin, 10)),
            transferOut,
            Transaction(Target, "2026-01-08", TransactionKind.TransferIn, (Fund, 10), (Coin, 10)) with { TransferOutTransactionId = transferOut.Id },
        ];

        var target = Calculate(prices, transactions, [Target], "2026-01-07", "2026-01-09");

        Assert.That(target.Period.Profit, Is.EqualTo(500m), "the fund comes in at its value of the day, the coin at its cost");
    }

    [Test]
    public void AnUnpairedTransferInIsADepositAtTheDaysValue()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-06", 110)],
            [Transaction(Target, "2026-01-06", TransactionKind.TransferIn, (Fund, 10))],
            [Target],
            from: null,
            to: "2026-01-06");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Deposits, last.Invested, last.Profit), Is.EqualTo((1100m, 1100m, 0m)));
            Assert.That(history.UnpairedTransfers, Has.Count.EqualTo(1));
        }
    }

    [TestCase("0.99", 0, 0)]
    [TestCase("1", 1, 1)]
    public void AnUnpairedTransferInOfCoinsWorthLessThanAKorunaIsDust(decimal value, decimal deposits, int reported)
    {
        var history = Calculate(
            [Price(Coin, "2026-01-06", value)],
            [Transaction(Target, "2026-01-06", TransactionKind.TransferIn, (Coin, 1))],
            [Target],
            from: null,
            to: "2026-01-06");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Value, last.Deposits, last.Invested), Is.EqualTo((value, deposits, deposits)), "dust is held, but neither deposited nor invested");
            Assert.That(history.UnpairedTransfers, Has.Count.EqualTo(reported), "dust is no unpaired transfer");
        }
    }

    [Test]
    public void APairedTransferOfCoinsWorthLessThanAKorunaStaysATransfer()
    {
        var history = Calculate(
            [Price(Coin, "2026-01-06", 0.5m)],
            [Transaction(Source, "2026-01-05", TransactionKind.Reward, (Coin, 1)), .. Transfer("2026-01-06", Coin, 1)],
            [Target],
            from: null,
            to: "2026-01-06");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days[^1].Deposits, Is.Zero, "a paired transfer is no deposit");
            Assert.That(history.Days[^1].Invested, Is.Zero, "the coins bring the cost of the reward");
        }
    }

    [Test]
    public void ATransferPairedWithAnotherAssetIsAnExchangeThatPassesOnTheCost()
    {
        HistoryPrice[] prices = [Price(Coin, "2026-01-05", 100), Price(Coin, "2026-01-06", 120), Price(Token, "2026-01-06", 4)];
        var transferOut = Transaction(Source, "2026-01-06", TransactionKind.TransferOut, (Coin, -10));
        var transferIn = Transaction(Target, "2026-01-06", TransactionKind.TransferIn, (Token, 290)) with { TransferOutTransactionId = transferOut.Id };
        HistoryTransaction[] transactions =
        [
            Deposit(Source, "2026-01-05", 1000),
            Transaction(Source, "2026-01-05", TransactionKind.Buy, (Czk, -1000), (Coin, 10)),
            transferOut,
            transferIn,
        ];

        var both = Calculate(prices, transactions, [Source, Target], from: null, to: "2026-01-06").Days[^1];
        var target = Calculate(prices, transactions, [Target], from: null, to: "2026-01-06").Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((both.Value, both.Deposits, both.Withdrawals, both.Invested), Is.EqualTo((1160m, 1000m, 0m, 1000m)), "an exchange within the selection is no flow");
            Assert.That((target.Value, target.Deposits, target.Invested), Is.EqualTo((1160m, 0m, 1000m)), "the tokens carry the cost of the coins given for them");
        }
    }

    [Test]
    public void ATransferPairedWithCashPassesItsValueOnAsTheCost()
    {
        var transferOut = Transaction(Source, "2026-01-06", TransactionKind.TransferOut, (Czk, -900));
        var transferIn = Transaction(Source, "2026-01-06", TransactionKind.TransferIn, (Coin, 10)) with { TransferOutTransactionId = transferOut.Id };

        var history = Calculate([Price(Coin, "2026-01-06", 100)], [Deposit(Source, "2026-01-06", 900), transferOut, transferIn], [Source], from: null, to: "2026-01-06");

        var last = history.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((last.Value, last.Deposits, last.Invested, last.Profit), Is.EqualTo((1000m, 900m, 900m, 100m)), "the coins cost the cash paid");
            Assert.That(history.UnpairedTransfers, Is.Empty);
        }
    }

    [Test]
    public void AConfirmedTransferCountsAsBeforeButIsNotReported()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-06", 110)];
        var unpaired = Transaction(Target, "2026-01-06", TransactionKind.TransferIn, (Fund, 10));

        var reported = Calculate(prices, [unpaired], [Target], from: null, to: "2026-01-06");
        var confirmed = Calculate(prices, [unpaired with { Confirmed = true }], [Target], from: null, to: "2026-01-06");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmed.Days, Is.EqualTo(reported.Days));
            Assert.That(confirmed.UnpairedTransfers, Is.Empty);
        }
    }

    [Test]
    public void ASaleListedBeforeATransferInOfTheSameDayTakesTheTransferredCost()
    {
        var transferIn = Transfer("2026-01-06", Fund, 10);
        var transferBack = Transfer("2026-01-07", Fund, 5, Target, Source);

        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110)],
            [
                .. Bought(Source, "2026-01-05", 10, 100),
                Transaction(Target, "2026-01-06", TransactionKind.Sell, (Fund, -5), (Czk, 550)),
                .. transferIn,
                .. transferBack,
            ],
            [Target],
            from: null,
            to: "2026-01-07");

        Assert.That(history.Days[^1].Invested, Is.EqualTo(500m), "half the cost came in and went back out with half the units");
    }

    [Test]
    public void ATransferOfTheWholePortfolioIsItsReturnOfTheDay()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110)],
            [.. Bought(Source, "2026-01-05", 10, 100), .. Transfer("2026-01-06", Fund, 10)],
            [Source],
            from: null,
            to: "2026-01-08");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days.Select(static day => day.Value), Is.EqualTo([1000m, 0m, 0m, 0m]));
            Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(0.1).Within(Tolerance));
        }
    }

    [Test]
    public void ADepositWithinThePeriodIsClearedFromTheTimeWeightedReturn()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110), Price(Fund, "2026-01-08", 121)],
            [.. Bought(Source, "2026-01-05", 10, 100), Deposit(Source, "2026-01-07", 1100)],
            [Source],
            from: null,
            to: "2026-01-08");

        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo((1.1 * 1.05) - 1).Within(Tolerance));
    }

    [Test]
    public void EachDayCarriesTheTimeWeightedReturnSinceThePeriodsFirstDay()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-06", 110), Price(Fund, "2026-01-08", 121)],
            [.. Bought(Source, "2026-01-05", 10, 100), Deposit(Source, "2026-01-07", 1100)],
            [Source],
            from: "2026-01-06",
            to: "2026-01-08");

        Assert.That(history.Days.Select(static day => day.TimeWeightedReturn), Is.EqualTo([0.1, 0.1, (1.1 * 1.05) - 1]).Within(Tolerance));
    }

    [Test]
    public void WithdrawalsAndTransfersOutOfTheSelectionAreOutflowsFromThePeriodsFirstDay()
    {
        var third = Guid.CreateVersion7();
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 120)],
            [
                Deposit(Source, "2026-01-05", 3000),
                Withdrawal(Source, "2026-01-05", 500),
                Withdrawal(Source, "2026-01-06", 200),
                Buy(Source, "2026-01-06", Fund, 10, 1000),
                .. Transfer("2026-01-07", Fund, 4, toPortfolioId: third),
                .. Transfer("2026-01-08", Czk, 300),
                Transaction(Source, "2026-01-08", TransactionKind.TransferOut, (Czk, -100)),
            ],
            [Source, Target],
            from: "2026-01-06",
            to: "2026-01-08");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days.Select(static day => day.Outflows), Is.EqualTo([200m, 680m, 780m]), "the period counts from zero, a transfer within the selection is no outflow");
            Assert.That(history.Days.Select(static day => day.InvestedOutflows), Is.EqualTo([200m, 600m, 700m]), "a paired transfer takes its cost out of the invested amount, a withdrawal its value");
            Assert.That(
                history.Outflows,
                Is.EqualTo(
                [
                    new HistoryOutflow(new DateOnly(2026, 1, 6), Source, TargetPortfolioId: null, 200m),
                    new HistoryOutflow(new DateOnly(2026, 1, 7), Source, third, 480m),
                    new HistoryOutflow(new DateOnly(2026, 1, 8), Source, TargetPortfolioId: null, 100m),
                ]),
                "a paired transfer names its target at the day's value, an unpaired one is a withdrawal");
        }
    }

    [Test]
    public void DepositsAndTransfersIntoTheSelectionAreInflowsOfThePeriod()
    {
        var third = Guid.CreateVersion7();
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 120)],
            [
                Deposit(third, "2026-01-05", 3000),
                Buy(third, "2026-01-05", Fund, 10, 1000),
                Deposit(Source, "2026-01-05", 500),
                Deposit(Source, "2026-01-06", 200),
                .. Transfer("2026-01-07", Fund, 4, fromPortfolioId: third, toPortfolioId: Source),
                .. Transfer("2026-01-08", Czk, 300),
                Transaction(Source, "2026-01-08", TransactionKind.TransferIn, (Czk, 100)),
            ],
            [Source, Target],
            from: "2026-01-06",
            to: "2026-01-08");

        Assert.That(
            history.Inflows,
            Is.EqualTo(
            [
                new HistoryInflow(new DateOnly(2026, 1, 6), Source, SourcePortfolioId: null, 200m),
                new HistoryInflow(new DateOnly(2026, 1, 7), Source, third, 480m),
                new HistoryInflow(new DateOnly(2026, 1, 8), Source, SourcePortfolioId: null, 100m),
            ]),
            "the period counts from its first day, a paired transfer names its source at the day's value, a transfer within the selection is no inflow and an unpaired one is a deposit");
    }

    [Test]
    public void AShortPeriodWithALargeMoveHasAMoneyWeightedReturn()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 110)],
            Bought(Source, "2026-01-05", 10, 100).ToArray(),
            [Source],
            from: null,
            to: "2026-01-07");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Period.MoneyWeightedReturn, Is.EqualTo(0.1).Within(1e-6), "the deposit counts from the start of its day");
            Assert.That(history.Period.MoneyWeightedReturnAnnual, Is.Null);
        }
    }

    [Test]
    public void TheMoneyWeightedReturnSolvesTheFlows()
    {
        // 1000 grows two years at 10 % and 1000 one year: 1210 + 1100 = 2310 = 20 units at 115.5.
        var grown = Calculate(
            [Price(Fund, "2024-01-02", 100), Price(Fund, "2025-12-31", 115.5m)],
            [.. Bought(Source, "2024-01-02", 10, 100), .. Bought(Source, "2025-01-01", 10, 100)],
            [Source],
            from: null,
            to: "2025-12-31");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(grown.Days[^1].Value, Is.EqualTo(2310m));
            Assert.That(grown.Period.MoneyWeightedReturnAnnual, Is.EqualTo(0.1).Within(1e-6));
            Assert.That(grown.Period.MoneyWeightedReturn, Is.EqualTo(0.21).Within(1e-6), "the period of 730 days");
        }
    }

    [Test]
    public void ADayWithAnEmptySelectionHasNoReturn()
    {
        var history = Calculate(
            [],
            [Deposit(Source, "2026-01-05", 1000), Withdrawal(Source, "2026-01-06", 1000), Deposit(Source, "2026-01-08", 500)],
            [Source],
            from: null,
            to: "2026-01-08");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Days[2].Value, Is.Zero);
            Assert.That(history.Period.TimeWeightedReturn, Is.Zero.Within(Tolerance));
            Assert.That(history.Period.TimeWeightedReturnAnnual, Is.Null, "a period of four days has no annual return");
        }
    }

    [Test]
    public void ARemainderBelowAPercentOfTheHighestValueHasNoReturn()
    {
        HistoryTransaction[] transactions = [Deposit(Source, "2026-01-05", 1000), Withdrawal(Source, "2026-01-06", 995), Transaction(Source, "2026-01-07", TransactionKind.Fee, (Czk, -5))];

        var whole = Calculate([], transactions, [Source], from: null, to: "2026-01-07");
        var lastDay = Calculate([], transactions, [Source], from: "2026-01-07", to: "2026-01-07");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(whole.Period.TimeWeightedReturn, Is.Zero.Within(Tolerance), "the fee eats the whole remainder of five");
            Assert.That(lastDay.Period.TimeWeightedReturn, Is.Zero.Within(Tolerance), "the highest value counts from before the period");
        }
    }

    [Test]
    public void ATransferOutTakesItsShareOfThePeak()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 200), Price(Fund, "2026-01-08", 300), Price(Fund, "2026-01-09", 400)];
        HistoryTransaction[] transactions = [.. Bought(Source, "2026-01-05", 100, 100), Transaction(Source, "2026-01-06", TransactionKind.TransferOut, (Fund, -99.6m))];

        var history = Calculate(prices, transactions, [Source], from: "2026-01-07", to: "2026-01-09");

        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(3.0).Within(Tolerance), "the remainder after a transfer out has its own return");
    }

    [Test]
    public void AnOutflowLowersTheHighestValueAtMostToAPercent()
    {
        HistoryTransaction[] transactions = [Deposit(Source, "2026-01-05", 1000), Withdrawal(Source, "2026-01-06", 999.99m), Transaction(Source, "2026-01-07", TransactionKind.Interest, (Czk, 0.01m))];

        var history = Calculate([], transactions, [Source], from: null, to: "2026-01-07");

        Assert.That(history.Period.TimeWeightedReturn, Is.Zero.Within(Tolerance), "a remainder of a haléř after a withdrawal has no return");
    }

    [TestCase("2026-01-08")]
    [TestCase("2026-01-01")]
    [TestCase(null)]
    public void PartsComputedTogetherEqualEachComputedAlone(string? from)
    {
        var other = Guid.CreateVersion7();

        HistoryPrice[] prices =
        [
            Price(Fund, "2026-01-05", 100),
            Price(Fund, "2026-01-07", 104),
            Price(Fund, "2026-01-09", 97),
            Price(Fund, "2026-01-11", 112),
            Price(Coin, "2026-01-05", 500),
            Price(Coin, "2026-01-09", 430),
            Price(Eur, "2026-01-05", 25),
            Price(Eur, "2026-01-10", 26),
            Price(EuroFund, "2026-01-05", 50),
            Price(EuroFund, "2026-01-11", 55),
        ];
        HistoryTransaction[] transactions =
        [
            .. Bought(Source, "2026-01-05", 10, 100),
            .. Transfer("2026-01-06", Fund, 4),
            Transaction(Target, "2026-01-07", TransactionKind.TransferIn, (Coin, 2)),
            Deposit(other, "2026-01-08", 2500),
            Transaction(other, "2026-01-08", TransactionKind.CurrencyExchange, (Czk, -2500), (Eur, 100)),
            Transaction(other, "2026-01-08", TransactionKind.Buy, (Eur, -100), (EuroFund, 2)),
            Transaction(other, "2026-01-08", TransactionKind.TransferIn, (Token, 5)),
            Transaction(Source, "2026-01-09", TransactionKind.Sell, (Fund, -3), (Czk, 330)),
            Transaction(Target, "2026-01-09", TransactionKind.TransferIn, (Coin, 1)),
            Transaction(other, "2026-01-09", TransactionKind.TransferIn, (Coin, 0.0001m)),
            .. Transfer("2026-01-10", Fund, 1, Target, other),
            Withdrawal(Source, "2026-01-11", 100),
        ];
        HashSet<Guid> selection = [Source, Target, other];
        HashSet<Guid>[] parts = [[Source], [Target], [other], [Source, Target], [Target, other]];
        var to = new DateOnly(2026, 1, 12);

        var fromDay = from is null ? (DateOnly?)null : DateOnly.Parse(from, CultureInfo.InvariantCulture);

        var together = InvestmentHistory.Calculate(Assets, prices, transactions, selection, parts, fromDay, to);
        var total = InvestmentHistory.Calculate(Assets, prices, transactions, selection, parts: [], from: null, to).Selected;

        using (Assert.EnterMultipleScope())
        {
            for (var part = 0; part < parts.Length; part++)
            {
                var alone = InvestmentHistory.Calculate(Assets, prices, transactions, parts[part], parts: [], together.Selected.Period.From, to).Selected;

                AssertSameHistory(together.Parts[part], alone, "a part counts from the selection's first day as if computed alone");
            }

            AssertSameHistory(together.Total, total, "the total is the selection from its first transaction");
        }
    }

    [Test]
    public void TheReturnsCountNoDaysBeforeTheFirstTransaction()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-07-01", 100), Price(Fund, "2026-12-29", 110)];
        var transactions = Bought(Source, "2026-07-01", 10, 100);

        var fromStart = Calculate(prices, transactions, [Source], from: null, "2026-12-29");
        var earlier = Calculate(prices, transactions, [Source], "2024-01-01", "2026-12-29");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(earlier.Period.MoneyWeightedReturn, Is.EqualTo(fromStart.Period.MoneyWeightedReturn).Within(Tolerance));
            Assert.That(earlier.Period.MoneyWeightedReturnAnnual, Is.Null, "half a year of history has no annual return");
            Assert.That(earlier.Period.TimeWeightedReturnAnnual, Is.Null);
        }
    }

    [Test]
    public void OneDepositHasTheSameMoneyAndTimeWeightedReturn()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 101), Price(Fund, "2026-01-06", 111.1m)],
            Bought(Source, "2026-01-05", 10, 100),
            [Source],
            from: null,
            "2026-01-06");

        Assert.That(history.Period.MoneyWeightedReturn, Is.EqualTo(history.Period.TimeWeightedReturn).Within(Tolerance), "a deposit counts from the start of its day");
    }

    [Test]
    public void MoneyInAndOutTheSameDayDoesNotMoveTheMoneyWeightedReturn()
    {
        HistoryPrice[] prices = [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-09", 110)];
        var bought = Bought(Source, "2026-01-05", 10, 100);

        var plain = Calculate(prices, bought, [Source], from: null, "2026-01-09");
        var passed = Calculate(prices, [.. bought, Deposit(Source, "2026-01-07", 100000), Withdrawal(Source, "2026-01-07", 100000)], [Source], from: null, "2026-01-09");

        Assert.That(passed.Period.MoneyWeightedReturn, Is.EqualTo(plain.Period.MoneyWeightedReturn).Within(Tolerance), "a day's flows count net");
    }

    [TestCase(1, false)]
    [TestCase(0.99, true)]
    [TestCase(0.001, true)]
    [TestCase(0, true)]
    public void ASelectionEmptiedBelowOnePercentOfItsHighestValueHasNoMoneyWeightedReturn(double left, bool dash)
    {
        var history = Calculate(
            [],
            [Deposit(Source, "2026-01-05", 100), Withdrawal(Source, "2026-01-06", 100 - (decimal)left)],
            [Source],
            from: null,
            "2026-01-09");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(history.Period.MoneyWeightedReturn is null, Is.EqualTo(dash));
            Assert.That(history.Period.MoneyWeightedReturnAnnual, Is.Null);
        }
    }

    [Test]
    public void ACollapseInPriceWithoutOutflowsHasItsLoss()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-09", 0.5m)],
            Bought(Source, "2026-01-05", 10, 100),
            [Source],
            from: null,
            "2026-01-09");

        Assert.That(history.Period.MoneyWeightedReturn, Is.EqualTo(-0.995).Within(1e-6));
    }

    [Test]
    public void TheHighestValueOfALaterPeriodCountsFromItsStart()
    {
        // 1 000 was held before the period, which starts and ends with 1.
        var history = Calculate(
            [],
            [Deposit(Source, "2026-01-05", 1000), Withdrawal(Source, "2026-01-06", 999)],
            [Source],
            "2026-01-08",
            "2026-01-09");

        Assert.That(history.Period.MoneyWeightedReturn, Is.Zero.Within(1e-6));
    }

    [Test]
    public void AnAssetWithoutPriceDropsOnlyTheDaysThatChangeItsQuantity()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 150), Price(Fund, "2026-01-09", 300)],
            [.. Bought(Source, "2026-01-05", 10, 100), Transaction(Source, "2026-01-06", TransactionKind.Reward, (Token, 5))],
            [Source],
            from: null,
            "2026-01-09");

        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(2).Within(Tolerance), "the unchanged holding without a price leaves the other days");
    }

    [Test]
    public void TheDayOfTheFirstPriceHasNoReturn()
    {
        // The fund grows from 100 to 110 on the day the token gets its price.
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 110), Price(Token, "2026-01-07", 1000), Price(Fund, "2026-01-08", 121)],
            [.. Bought(Source, "2026-01-05", 10, 100), Transaction(Source, "2026-01-05", TransactionKind.Reward, (Token, 1))],
            [Source],
            from: null,
            "2026-01-08");

        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo((2210d / 2100) - 1).Within(Tolerance), "only the day after the first price counts");
    }

    [Test]
    public void AnOutflowLowersTheHighestValueBesideAnAssetWithoutPrice()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-08", 110)],
            [
                .. Bought(Source, "2026-01-05", 1000, 100),
                Transaction(Source, "2026-01-05", TransactionKind.Reward, (Token, 1)),
                Transaction(Source, "2026-01-06", TransactionKind.Sell, (Fund, -999.5m), (Czk, 99950)),
                Withdrawal(Source, "2026-01-06", 99950),
            ],
            [Source],
            from: null,
            "2026-01-08");

        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo(0.1).Within(Tolerance), "what is left still has its return");
    }

    [Test]
    public void ADayTradingAnAssetWithoutPriceBackToTheSameQuantityHasNoReturn()
    {
        var history = Calculate(
            [Price(Fund, "2026-01-05", 100), Price(Fund, "2026-01-07", 110)],
            [
                .. Bought(Source, "2026-01-05", 10, 100),
                Deposit(Source, "2026-01-05", 500),
                Transaction(Source, "2026-01-05", TransactionKind.Reward, (Token, 5)),
                Transaction(Source, "2026-01-06", TransactionKind.Exchange, (Czk, -500), (Token, 1)),
                Transaction(Source, "2026-01-06", TransactionKind.Exchange, (Token, -1), (Czk, 100)),
            ],
            [Source],
            from: null,
            "2026-01-07");

        // Only the 7th counts: 1 100 and 100 of cash against 1 000 and 100.
        Assert.That(history.Period.TimeWeightedReturn, Is.EqualTo((1200d / 1100) - 1).Within(Tolerance), "the loss on what has no price is no return");
    }

    private static void AssertSameHistory(History actual, History expected, string rule)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual.Days, Is.EqualTo(expected.Days), rule);
            Assert.That(actual.Period, Is.EqualTo(expected.Period), rule);
            Assert.That(actual.AssetsWithoutPrice, Is.EqualTo(expected.AssetsWithoutPrice), rule);
            Assert.That(actual.UnpairedTransfers, Is.EqualTo(expected.UnpairedTransfers), rule);
            Assert.That(actual.Inflows, Is.EqualTo(expected.Inflows), rule);
            Assert.That(actual.Outflows, Is.EqualTo(expected.Outflows), rule);
        }
    }

    private static History Calculate(HistoryPrice[] prices, HistoryTransaction[] transactions, Guid[] portfolioIds, string? from, string to)
    {
        var fromDay = from is null ? (DateOnly?)null : DateOnly.Parse(from, CultureInfo.InvariantCulture);

        return InvestmentHistory.Calculate(Assets, prices, transactions, portfolioIds.ToHashSet(), parts: [], fromDay, DateOnly.Parse(to, CultureInfo.InvariantCulture))
            .Selected;
    }

    /// <summary>
    /// The number at the scale of the database's numeric(38,18).
    /// </summary>
    private static decimal Padded(decimal value)
    {
        return value + 0.000000000000000000m;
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

    private static HistoryTransaction Deposit(Guid portfolioId, string day, decimal amount)
    {
        return Transaction(portfolioId, day, TransactionKind.Deposit, (Czk, amount));
    }

    private static HistoryTransaction Withdrawal(Guid portfolioId, string day, decimal amount)
    {
        return Transaction(portfolioId, day, TransactionKind.Withdrawal, (Czk, -amount));
    }

    private static HistoryTransaction Buy(Guid portfolioId, string day, Guid assetId, decimal quantity, decimal paid)
    {
        return Transaction(portfolioId, day, TransactionKind.Buy, (Czk, -paid), (assetId, quantity));
    }

    /// <summary>
    /// A deposit of the price and a buy of the fund for it.
    /// </summary>
    private static HistoryTransaction[] Bought(Guid portfolioId, string day, decimal quantity, decimal price)
    {
        return [Deposit(portfolioId, day, quantity * price), Buy(portfolioId, day, Fund, quantity, quantity * price)];
    }

    /// <summary>
    /// The paired transfer in comes first, so the order of the source never matters.
    /// </summary>
    private static IReadOnlyList<HistoryTransaction> Transfer(string day, Guid assetId, decimal quantity, Guid? fromPortfolioId = null, Guid? toPortfolioId = null)
    {
        var transferOut = Transaction(fromPortfolioId ?? Source, day, TransactionKind.TransferOut, (assetId, -quantity));
        var transferIn = Transaction(toPortfolioId ?? Target, day, TransactionKind.TransferIn, (assetId, quantity)) with { TransferOutTransactionId = transferOut.Id };

        return [transferIn, transferOut];
    }
}
