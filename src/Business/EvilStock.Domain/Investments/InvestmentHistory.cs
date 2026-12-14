namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The state and the indicators of a selection of portfolios, day by day, computed from transactions and prices.
/// </summary>
public static class InvestmentHistory
{
    private const double DaysInYear = 365;

    // A day whose base is below this share of the highest earlier value has no return.
    private const decimal MinBaseShare = 0.01m;

    /// <summary>
    /// The days from <paramref name="from"/> to <paramref name="to"/>; <paramref name="from"/> defaults to the
    /// selection's first transaction, or to <paramref name="to"/> without one, and is not after it.
    /// </summary>
    public static History Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        DateOnly? from,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, portfolioIds, to);

        var firstDay = from ?? ledger.FirstSelectedDay ?? to;
        var dayBefore = firstDay.AddDays(-1);
        var firstBooked = ledger.FirstDay is { } ledgerStart && ledgerStart < firstDay ? ledgerStart : firstDay;

        // Before the first booked day everything is zero.
        var start = (Deposits: 0m, Withdrawals: 0m, Invested: 0m, Value: 0m);
        var (value, complete, peak) = (0m, true, 0m);
        var timeWeighted = 1d;
        var flows = new List<(int Offset, decimal Flow)>();
        var days = new List<HistoryDay>();

        for (var day = firstBooked; day <= to; day = day.AddDays(1))
        {
            var (inflow, outflow) = ledger.BookDay(day, day >= firstDay);

            var (previousValue, previousComplete) = (value, complete);

            peak = Math.Max(peak, previousValue);
            (value, complete) = ledger.Value(day >= firstDay);

            if (day == dayBefore)
                start = (ledger.Deposits, ledger.Withdrawals, ledger.Invested, value);

            if (day <= dayBefore)
                continue;

            // The day's return is cleared of its flows; a day with next to nothing to grow from or to end with,
            // or valued without a price, has none.
            var denominator = previousValue + inflow;
            var numerator = value + outflow;

            if (denominator > 0 && numerator > 0 && denominator >= peak * MinBaseShare && complete && previousComplete)
                timeWeighted *= (double)(numerator / denominator);

            if (inflow != outflow)
                flows.Add((day.DayNumber - dayBefore.DayNumber, inflow - outflow));

            days.Add(new HistoryDay(day, value, ledger.Deposits, ledger.Withdrawals, ledger.Invested, value - ledger.Invested));
        }

        var length = to.DayNumber - dayBefore.DayNumber;
        var years = length / DaysInYear;
        var longerThanYear = length > DaysInYear;
        var moneyWeighted = MoneyWeightedRate(start.Value, flows, length, value);
        var period = new HistoryPeriod(
            firstDay,
            to,
            ledger.Deposits - start.Deposits,
            ledger.Withdrawals - start.Withdrawals,
            value - start.Value - (ledger.Invested - start.Invested),
            timeWeighted - 1,
            longerThanYear ? Math.Pow(timeWeighted, 1 / years) - 1 : null,
            moneyWeighted,
            longerThanYear && moneyWeighted is { } rate ? Math.Pow(1 + rate, 1 / years) - 1 : null);

        return new History(days, period, ledger.AssetsWithoutPrice, ledger.UnpairedTransfers, ledger.TransferValues);
    }

    /// <summary>
    /// The rate over the whole period at which the start value and the flows, each for the rest of the period from its
    /// day's offset, grow into the end value; found by bisection, <see langword="null"/> where no rate between −100 % and
    /// 100 000 % solves them.
    /// </summary>
    private static double? MoneyWeightedRate(decimal startValue, IReadOnlyList<(int Offset, decimal Flow)> flows, int length, decimal endValue)
    {
        if (startValue == 0 && flows.Count == 0)
            return null;

        double Excess(double rate)
        {
            var grown = (double)startValue * (1 + rate);

            foreach (var (offset, flow) in flows)
                grown += (double)flow * Math.Pow(1 + rate, (length - offset) / (double)length);

            return grown - (double)endValue;
        }

        var low = -0.9999;
        var high = 1000d;
        var lowExcess = Excess(low);
        var highExcess = Excess(high);

        if (double.IsNaN(lowExcess) || double.IsNaN(highExcess) || Math.Sign(lowExcess) == Math.Sign(highExcess))
            return null;

        var lowSign = Math.Sign(lowExcess);

        for (var iteration = 0; iteration < 200; iteration++)
        {
            var middle = (low + high) / 2;

            if (Math.Sign(Excess(middle)) == lowSign)
                low = middle;
            else
                high = middle;
        }

        return (low + high) / 2;
    }
}
