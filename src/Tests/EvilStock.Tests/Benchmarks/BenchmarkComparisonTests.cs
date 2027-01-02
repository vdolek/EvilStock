using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Benchmarks;

public class BenchmarkComparisonTests
{
    private const double Tolerance = 1e-9;

    private static readonly Guid Czk = Guid.CreateVersion7();

    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly Guid Source = Guid.CreateVersion7();

    private static readonly Guid Target = Guid.CreateVersion7();

    private static readonly HistoryAsset[] Assets =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Fund, AssetKind.Fund, Czk, "FUND"),
    ];

    // The fund is the benchmark: 100, 120, 90, 110 and 132 from 5 to 9 January 2026.
    private static readonly decimal[] Closes = [100, 120, 90, 110, 132];

    [Test]
    public void ASelectionHoldingOnlyTheBenchmarkMatchesItsShadow()
    {
        var history = Calculate([.. Bought("2026-01-05", 10, 100), .. Bought("2026-01-07", 5, 90), Sell("2026-01-08", 2, 110), Withdrawal("2026-01-08", 220)], from: null);

        var outcome = BenchmarkComparison.Calculate(history, Series())!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Days.Select(static day => day.ShadowValue), Is.EqualTo(history.Days.Select(static day => day.Value)).Within(1e-9m), "the shadow buys and sells at the level of the day");
            Assert.That(outcome.Return, Is.EqualTo(0.32).Within(Tolerance), "the benchmark's return is the change of its level");
        }
    }

    [Test]
    public void APeriodWithinTheHistoryStartsWithTheSelectionsValue()
    {
        // Cash only, so the selection stays at 1 000 while the benchmark grows by 32 % from 5 January.
        var history = Calculate([Deposit("2026-01-04", 1000)], from: "2026-01-06");

        var outcome = BenchmarkComparison.Calculate(history, Series())!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Return, Is.EqualTo(0.32).Within(Tolerance), "the return starts on the day before the period");
            Assert.That(outcome.ShadowValue, Is.EqualTo(1320m).Within(1e-9m));
            Assert.That(outcome.ReturnAnnual, Is.Null, "a period of a year or shorter has no annual return");
        }
    }

    [Test]
    public void ATransferOverTheSelectionsEdgeIsAFlowAtTheMarketPrice()
    {
        // The selection is the target; the fund moves in on 7 January at 90 a unit.
        var history = Calculate([.. Bought("2026-01-05", 10, 100, Source), .. Transfer("2026-01-07", 10)], from: null, portfolioId: Target);

        var outcome = BenchmarkComparison.Calculate(history, Series())!;

        Assert.That(outcome.ShadowValue, Is.EqualTo(10 * 132m).Within(1e-9m), "the shadow buys 900 worth of the benchmark at 90");
    }

    [Test]
    public void AWithdrawalBeyondTheShadowLeavesItNegative()
    {
        // The cash selection gains nothing; the benchmark falls from 120 to 90 before the withdrawal.
        var history = Calculate([Deposit("2026-01-06", 1200), Withdrawal("2026-01-07", 1000)], from: null);

        var outcome = BenchmarkComparison.Calculate(history, Series())!;

        Assert.That(outcome.ShadowValue, Is.EqualTo(-100m * 132 / 90 * 1.0m).Within(1e-6m), "900 left after the fall cannot pay 1 000");
    }

    [Test]
    public void ASingleDepositEarnsTheBenchmarksReturn()
    {
        // Three days from 7 January, the benchmark 10 % up on each.
        var history = Calculate([Deposit("2026-01-07", 1000)], from: null);
        var series = new BenchmarkSeries(Day("2026-01-04"), [100, 100, 100, 110, 121, 133.1]);

        var outcome = BenchmarkComparison.Calculate(history, series)!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.Return, Is.EqualTo(0.331).Within(Tolerance));
            Assert.That(outcome.MoneyWeightedReturn, Is.EqualTo(outcome.Return).Within(Tolerance), "one deposit earns the benchmark's return");
        }
    }

    [Test]
    public void AnEmptiedShadowHasNoMoneyWeightedReturn()
    {
        // 9.95 of 10 units are sold and withdrawn; 6.60 is left of the highest 1 200.
        var history = Calculate([.. Bought("2026-01-05", 10, 100), Sell("2026-01-08", 9.95m, 110), Withdrawal("2026-01-08", 1094.5m)], from: null);

        var outcome = BenchmarkComparison.Calculate(history, Series())!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome.MoneyWeightedReturn, Is.Null);
            Assert.That(history.Period.MoneyWeightedReturn, Is.Null);
        }
    }

    [Test]
    public void AShadowThatFellInPriceHasItsLoss()
    {
        var history = Calculate([Deposit("2026-01-07", 1000)], from: null);
        var series = new BenchmarkSeries(Day("2026-01-04"), [100, 100, 100, 100, 100, 0.5]);

        Assert.That(BenchmarkComparison.Calculate(history, series)!.MoneyWeightedReturn, Is.Not.Null);
    }

    [Test]
    public void ABenchmarkWithoutALevelBeforeThePeriodHasNoOutcome()
    {
        var history = Calculate([Deposit("2026-01-05", 1000)], from: null);

        Assert.That(BenchmarkComparison.Calculate(history, new BenchmarkSeries(Day("2026-01-05"), [1, 1, 1, 1, 1])), Is.Null);
    }

    private static BenchmarkSeries Series()
    {
        return new BenchmarkSeries(Day("2026-01-04"), [100, .. Closes.Select(static close => (double?)(double)close)]);
    }

    private static History Calculate(HistoryTransaction[] transactions, string? from, Guid? portfolioId = null)
    {
        var prices = Closes.Select(static (close, index) => new HistoryPrice(Fund, Day("2026-01-05").AddDays(index), close)).ToArray();
        var fromDay = from is null ? (DateOnly?)null : Day(from);

        return InvestmentHistory.Calculate(Assets, prices, transactions, new HashSet<Guid> { portfolioId ?? Source }, parts: [], fromDay, Day("2026-01-09")).Selected;
    }

    private static DateOnly Day(string day)
    {
        return DateOnly.Parse(day, CultureInfo.InvariantCulture);
    }

    private static HistoryTransaction Transaction(Guid portfolioId, string day, TransactionKind kind, params HistoryEntry[] entries)
    {
        return new HistoryTransaction(Guid.CreateVersion7(), portfolioId, Day(day), kind, TransferOutTransactionId: null, Confirmed: false, entries);
    }

    private static HistoryTransaction Deposit(string day, decimal amount)
    {
        return Transaction(Source, day, TransactionKind.Deposit, new HistoryEntry(Czk, amount));
    }

    private static HistoryTransaction Withdrawal(string day, decimal amount)
    {
        return Transaction(Source, day, TransactionKind.Withdrawal, new HistoryEntry(Czk, -amount));
    }

    private static HistoryTransaction Sell(string day, decimal quantity, decimal price)
    {
        return Transaction(Source, day, TransactionKind.Sell, new HistoryEntry(Fund, -quantity), new HistoryEntry(Czk, quantity * price));
    }

    private static IReadOnlyList<HistoryTransaction> Bought(string day, decimal quantity, decimal price, Guid? portfolioId = null)
    {
        var portfolio = portfolioId ?? Source;

        return
        [
            Transaction(portfolio, day, TransactionKind.Deposit, new HistoryEntry(Czk, quantity * price)),
            Transaction(portfolio, day, TransactionKind.Buy, new HistoryEntry(Czk, -quantity * price), new HistoryEntry(Fund, quantity)),
        ];
    }

    private static IReadOnlyList<HistoryTransaction> Transfer(string day, decimal quantity)
    {
        var transferOut = Transaction(Source, day, TransactionKind.TransferOut, new HistoryEntry(Fund, -quantity));
        var transferIn = Transaction(Target, day, TransactionKind.TransferIn, new HistoryEntry(Fund, quantity)) with { TransferOutTransactionId = transferOut.Id };

        return [transferIn, transferOut];
    }
}
