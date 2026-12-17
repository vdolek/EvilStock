using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// What a projection takes from the whole calendar months of a history from <c>From</c> to <c>To</c>: the mean and the
/// sample deviation of their log returns, the mean of their deposits, and the line fitted to their deposits by the
/// month's order from 0.
/// </summary>
public sealed record ProjectionBasis(
    DateOnly From,
    DateOnly To,
    int Months,
    double MeanLogReturn,
    double Deviation,
    double AverageDeposit,
    double DepositIntercept,
    double DepositSlope)
{
    public const int MinMonths = 2;

    public const int FullMonths = 12;

    public bool ShortHistory => this.Months < FullMonths;

    public double AnnualReturn => Math.Exp(12 * this.MeanLogReturn) - 1;

    public double AnnualVolatility => this.Deviation * Math.Sqrt(12);

    public double DepositTrendAnnual => 12 * this.DepositSlope;

    /// <summary>
    /// The basis of the <paramref name="history"/> ending today; none with fewer than <see cref="MinMonths"/> whole
    /// months. Only deposits count, not withdrawals.
    /// </summary>
    public static ProjectionBasis? Calculate(History history)
    {
        var days = history.Days;
        var first = days[0].Day;
        var today = days[^1].Day;
        var depositsBefore = days[^1].Deposits - history.Period.Deposits;
        var month = first.Day == 1 ? first : new DateOnly(first.Year, first.Month, 1).AddMonths(1);
        List<HistoryMonth> months = [];

        for (; MonthEnd(month) <= today; month = month.AddMonths(1))
        {
            var end = days[MonthEnd(month).DayNumber - first.DayNumber];
            var before = month == first ? null : days[month.DayNumber - first.DayNumber - 1];

            months.Add(new HistoryMonth(
                Math.Log((1 + end.TimeWeightedReturn) / (1 + (before?.TimeWeightedReturn ?? 0))),
                (double)(end.Deposits - (before?.Deposits ?? depositsBefore))));
        }

        if (months.Count < MinMonths)
            return null;

        var meanReturn = months.Average(static item => item.LogReturn);
        var variance = months.Sum(item => Math.Pow(item.LogReturn - meanReturn, 2)) / (months.Count - 1);
        var meanDeposit = months.Average(static item => item.Deposit);
        var meanOrder = (months.Count - 1) / 2d;
        var covariance = months
            .Select((item, order) => (order - meanOrder) * (item.Deposit - meanDeposit))
            .Sum();
        var spread = Enumerable.Range(0, months.Count).Sum(order => Math.Pow(order - meanOrder, 2));
        var slope = covariance / spread;

        return new ProjectionBasis(
            month.AddMonths(-months.Count),
            month.AddDays(-1),
            months.Count,
            meanReturn,
            Math.Sqrt(variance),
            Math.Max(0, meanDeposit),
            meanDeposit - (slope * meanOrder),
            slope);
    }

    /// <summary>
    /// The deposit of a whole month containing <paramref name="day"/>, after <see cref="To"/>; a trend below zero is
    /// zero.
    /// </summary>
    public double MonthlyDeposit(DepositMode mode, DateOnly day)
    {
        var order = this.Months - 1 + (((day.Year - this.To.Year) * 12) + day.Month - this.To.Month);

        return mode switch
        {
            DepositMode.None => 0,
            DepositMode.Average => this.AverageDeposit,
            DepositMode.Trend => Math.Max(0, this.DepositIntercept + (this.DepositSlope * order)),
            _ => throw new UnreachableException(),
        };
    }

    private static DateOnly MonthEnd(DateOnly month)
    {
        return new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
    }

    /// <summary>
    /// The log return and the deposits of a whole month.
    /// </summary>
    private sealed record HistoryMonth(double LogReturn, double Deposit);
}
