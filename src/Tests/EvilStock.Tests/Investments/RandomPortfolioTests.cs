using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// The calculations against an independent recalculation on generated portfolios.
/// </summary>
[Parallelizable(ParallelScope.Children)]
public class RandomPortfolioTests
{
    private const decimal Tolerance = 0.000001m;

    private const double ReturnTolerance = 1e-9;

    private static readonly int[] Seeds = Enumerable.Range(1, 120).ToArray();

    [TestCaseSource(nameof(Seeds))]
    public void TheCalculationsAgreeWithAnIndependentRecalculation(int seed)
    {
        var world = new RandomWorld(seed);
        var ledger = new ReferenceLedger(world);
        var all = RandomWorld.PortfolioIds;
        var middle = world.First.AddDays(new Random(seed).Next(30, 400));

        foreach (var selection in new Guid[][] { [.. all], [all[0]], [all[1]] })
        {
            foreach (var from in new DateOnly?[] { null, middle })
            {
                var portfolioIds = selection.ToHashSet();
                var expected = new ReferenceSelection(ledger, world, portfolioIds, from);
                var actual = InvestmentHistory.Calculate(RandomWorld.Assets, world.Prices, world.Transactions, portfolioIds, [], from, world.Last);

                using (Assert.EnterMultipleScope())
                {
                    AssertDays(actual.Selected, expected);
                    AssertReturns(actual.Selected.Period, expected);
                    AssertHoldings(world, portfolioIds, from, expected);
                    AssertCurrencyEffect(world, portfolioIds, from, expected);

                    if (from > expected.FirstTransactionDay)
                        AssertChaining(actual);
                }
            }
        }
    }

    private static void AssertDays(History actual, ReferenceSelection expected)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual.Days.Select(static day => day.Day), Is.EqualTo(expected.Days.Select(static day => day.Day)));
            Assert.That(actual.Days.Select(static day => day.Value), Is.EqualTo(expected.Days.Select(static day => day.Value)).Within(Tolerance), "value");
            Assert.That(actual.Days.Select(static day => day.Invested), Is.EqualTo(expected.Days.Select(static day => day.Invested)).Within(Tolerance), "invested");
            Assert.That(actual.Days.Select(static day => day.Deposits), Is.EqualTo(expected.Days.Select(static day => day.Deposits)).Within(Tolerance), "deposits");
            Assert.That(actual.Days.Select(static day => day.Withdrawals), Is.EqualTo(expected.Days.Select(static day => day.Withdrawals)).Within(Tolerance), "withdrawals");
            Assert.That(actual.Days.Select(static day => day.Profit), Is.EqualTo(expected.Days.Select(static day => day.Value - day.Invested)).Within(Tolerance), "profit");
            Assert.That(actual.Days.Select(static day => day.PeriodProfit), Is.EqualTo(expected.Days.Select(static day => day.PeriodProfit)).Within(Tolerance), "profit of the period");
            Assert.That(actual.Days.Select(static day => day.TimeWeightedReturn), Is.EqualTo(expected.Days.Select(static day => day.TimeWeightedReturn)).Within(ReturnTolerance), "time-weighted return");
            Assert.That(actual.AssetsWithoutPrice, Is.Empty);
            Assert.That(actual.UnpairedTransfers, Is.Empty);
        }
    }

    private static void AssertReturns(HistoryPeriod actual, ReferenceSelection expected)
    {
        using (Assert.EnterMultipleScope())
        {
            var dayBefore = expected.From.AddDays(-1);

            Assert.That(actual.StartValue, Is.EqualTo(expected.StartValue).Within(Tolerance));
            Assert.That(actual.TimeWeightedReturn, Is.EqualTo(expected.Days[^1].TimeWeightedReturn).Within(ReturnTolerance));

            // A period starting before the selection's first transaction is left out of what depends on its length.
            if (expected.From < expected.FirstTransactionDay)
                return;

            var length = expected.To.DayNumber - dayBefore.DayNumber;
            var rates = ReferenceRates.Solve(expected.StartValue, expected.Flows, length, expected.Days[^1].Value);

            if (actual.MoneyWeightedReturn is { } rate)
                Assert.That(rates, Has.Some.EqualTo(rate).Within(ReturnTolerance * Math.Max(1, Math.Abs(rate))), "money-weighted return");
            else
                Assert.That(rates, Is.Empty, "a money-weighted return exists");

            Assert.That(actual.TimeWeightedReturnAnnual, Is.EqualTo(Annual(actual.TimeWeightedReturn, dayBefore, expected.To)).Within(ReturnTolerance));
            Assert.That(actual.MoneyWeightedReturnAnnual, Is.EqualTo(Annual(actual.MoneyWeightedReturn, dayBefore, expected.To)).Within(ReturnTolerance));
        }
    }

    private static double? Annual(double? periodReturn, DateOnly dayBefore, DateOnly to)
    {
        if (periodReturn is not { } value || dayBefore >= to.AddYears(-1))
            return null;

        return Math.Pow(1 + value, 365d / (to.DayNumber - dayBefore.DayNumber)) - 1;
    }

    private static void AssertHoldings(RandomWorld world, IReadOnlySet<Guid> portfolioIds, DateOnly? from, ReferenceSelection expected)
    {
        using (Assert.EnterMultipleScope())
        {
            var actual = AssetHoldings.Calculate(RandomWorld.Assets, world.Prices, world.Transactions, portfolioIds, from, world.Last)
                .Assets
                .SelectMany(static asset => asset.Portfolios)
                .ToDictionary(static holding => (holding.PortfolioId, holding.AssetId));
            var holdings = expected.Holdings();

            Assert.That(actual.Keys, Is.SupersetOf(holdings.Where(static pair => pair.Value.Quantity != 0).Select(static pair => pair.Key)));

            foreach (var (key, holding) in actual)
            {
                var own = holdings.GetValueOrDefault(key) ?? new ReferenceHolding(0, 0, 0);

                Assert.That(holding.Quantity, Is.EqualTo(own.Quantity).Within(Tolerance), "quantity");
                Assert.That(holding.Cost, Is.EqualTo(own.Cost).Within(Tolerance), "cost");
                Assert.That(holding.Value ?? 0, Is.EqualTo(own.Value).Within(Tolerance), "value of a holding");
            }
        }
    }

    private static void AssertCurrencyEffect(RandomWorld world, IReadOnlySet<Guid> portfolioIds, DateOnly? from, ReferenceSelection expected)
    {
        using (Assert.EnterMultipleScope())
        {
            var actual = Allocation.ByCurrencies(RandomWorld.Assets, world.Prices, world.Transactions, portfolioIds, from, world.Last).Effect;

            Assert.That(actual.Profit, Is.EqualTo(expected.Days[^1].PeriodProfit).Within(Tolerance), "the parts add up to the profit of the period");
            Assert.That(actual.Parts.Sum(static part => part.Profit), Is.EqualTo(actual.Profit).Within(Tolerance));
            Assert.That(actual.Parts.Select(static part => part.Price + part.Income + (part.Fx ?? 0)), Is.EqualTo(actual.Parts.Select(static part => part.Profit)).Within(Tolerance));
            Assert.That(actual.Income, Is.EqualTo(expected.Income).Within(Tolerance), "income and fees");
            Assert.That(actual.Fx, Is.EqualTo(expected.ExchangeEffects.Values.Sum()).Within(Tolerance), "exchange rate effect");

            foreach (var part in actual.Parts)
                Assert.That(part.Fx ?? 0, Is.EqualTo(expected.ExchangeEffects.GetValueOrDefault(part.Key)).Within(Tolerance), "exchange rate effect of a currency");
        }
    }

    /// <summary>
    /// The return to the day before the range chained with the range's return is the return from the start.
    /// </summary>
    private static void AssertChaining(HistorySet history)
    {
        var before = history.Total.Days.Last(day => day.Day < history.Selected.Period.From);
        var chained = (1 + before.TimeWeightedReturn) * (1 + history.Selected.Period.TimeWeightedReturn);

        Assert.That(chained, Is.EqualTo(1 + history.Total.Period.TimeWeightedReturn).Within(ReturnTolerance), "adjacent periods chain");
    }
}
