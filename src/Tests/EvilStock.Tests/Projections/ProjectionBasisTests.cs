using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Tests.Projections;

public class ProjectionBasisTests
{
    private const double Tolerance = 1e-12;

    [Test]
    public void AMonthsReturnIsTheLogOfItsChainedDailyReturn()
    {
        // The return since the first day is 10 % at the end of January, 21 % of February, 33.1 % of March.
        var history = History("2026-01-01", "2026-03-31", static day => Math.Pow(1.1, day.Month) - 1, static _ => 0);

        var basis = ProjectionBasis.Calculate(history)!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That((basis.From, basis.To, basis.Months), Is.EqualTo((new DateOnly(2026, 1, 1), new DateOnly(2026, 3, 31), 3)));
            Assert.That(basis.MeanLogReturn, Is.EqualTo(Math.Log(1.1)).Within(Tolerance));
            Assert.That(basis.Deviation, Is.Zero.Within(Tolerance));
            Assert.That(basis.AnnualReturn, Is.EqualTo(Math.Pow(1.1, 12) - 1).Within(Tolerance));
        }
    }

    [Test]
    public void TheFirstAndTheCurrentMonthCountOnlyWhole()
    {
        // January from the 15th and April to the 10th go up by half; February and March by 10 % and 20 %.
        static double TimeWeightedReturn(DateOnly day)
        {
            return day.Month switch
            {
                1 => 0.5,
                2 => 0.65,
                3 => 0.98,
                _ => 1.97,
            };
        }

        var history = History("2026-01-15", "2026-04-10", TimeWeightedReturn, static _ => 0);

        var basis = ProjectionBasis.Calculate(history)!;
        double[] returns = [Math.Log(1.1), Math.Log(1.2)];

        using (Assert.EnterMultipleScope())
        {
            Assert.That((basis.From, basis.To, basis.Months), Is.EqualTo((new DateOnly(2026, 2, 1), new DateOnly(2026, 3, 31), 2)));
            Assert.That(basis.MeanLogReturn, Is.EqualTo(returns.Average()).Within(Tolerance));
            Assert.That(basis.Deviation, Is.EqualTo(Math.Abs(returns[1] - returns[0]) / Math.Sqrt(2)).Within(Tolerance), "the sample deviation divides by n − 1");
        }
    }

    [Test]
    public void AMonthsDepositIsTheChangeOfDepositsAndTheTrendFitsTheirLine()
    {
        // 1 000 was deposited before the history; then 100, 200 and 300 a month.
        var history = History("2026-01-01", "2026-03-31", static _ => 0, static day => 1000 + (day.Month * (day.Month + 1) * 50), depositsBefore: 1000);

        var basis = ProjectionBasis.Calculate(history)!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(basis.AverageDeposit, Is.EqualTo(200).Within(Tolerance));
            Assert.That(basis.DepositIntercept, Is.EqualTo(100).Within(Tolerance));
            Assert.That(basis.DepositSlope, Is.EqualTo(100).Within(Tolerance));
            Assert.That(basis.MonthlyDeposit(DepositMode.Trend, new DateOnly(2026, 5, 31)), Is.EqualTo(500).Within(Tolerance), "the trend continues the order of the months");
        }
    }

    [Test]
    public void FewerThanTwoWholeMonthsHaveNoBasis()
    {
        var history = History("2026-01-02", "2026-03-30", static _ => 0, static _ => 0);

        Assert.That(ProjectionBasis.Calculate(history), Is.Null);
    }

    private static History History(string from, string today, Func<DateOnly, double> timeWeightedReturn, Func<DateOnly, decimal> deposits, decimal depositsBefore = 0)
    {
        var first = DateOnly.Parse(from, CultureInfo.InvariantCulture);
        var last = DateOnly.Parse(today, CultureInfo.InvariantCulture);
        List<HistoryDay> days = [];

        for (var day = first; day <= last; day = day.AddDays(1))
            days.Add(new HistoryDay(day, 0, deposits(day), 0, 0, 0, 0, 0, 0, timeWeightedReturn(day)));

        var period = new HistoryPeriod(first, last, 0, days[^1].Deposits - depositsBefore, 0, 0, 0, TimeWeightedReturnAnnual: null, MoneyWeightedReturn: null, MoneyWeightedReturnAnnual: null);

        return new History(days, period, [], [], new Dictionary<Guid, decimal?>(), [], []);
    }
}
