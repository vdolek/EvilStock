using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The totals and the indicators of one selection of portfolios from its first day, taken from the ledger's booked days.
/// </summary>
internal sealed class SelectionTotals(InvestmentLedger ledger, IReadOnlySet<Guid> portfolioIds, DateOnly firstDay)
{
    private const double DaysInYear = 365;

    // A day whose base is below this share of the highest earlier value has no return.
    private const decimal MinBaseShare = 0.01m;

    private readonly List<int> portfolios = ledger.PortfolioIndexes(portfolioIds);

    private readonly DateOnly dayBefore = firstDay.AddDays(-1);

    private readonly List<Guid> unpairedTransfers = [];

    // The value of the day of each selected transfer without its other side, confirmed or not; none where an asset had
    // no price.
    private readonly Dictionary<Guid, decimal?> transferValues = [];

    private readonly SortedSet<int> withoutPrice = [];

    private readonly List<(int Offset, decimal Flow)> flows = [];

    private readonly List<HistoryDay> days = [];

    private readonly List<HistoryInflow> inflows = [];

    private readonly List<HistoryOutflow> outflows = [];

    private decimal periodOutflows;

    private decimal periodInvestedOutflows;

    private decimal deposits;

    private decimal withdrawals;

    private decimal invested;

    // Before the first booked day everything is zero.
    private (decimal Deposits, decimal Withdrawals, decimal Invested, decimal Value) start;

    private decimal value;

    private bool complete = true;

    private decimal peak;

    private double timeWeighted = 1;

    public DateOnly FirstDay { get; } = firstDay;

    /// <summary>
    /// Takes a day the ledger booked. An unpaired transfer is counted and an asset without a price noted only from the
    /// first day.
    /// </summary>
    public void BookDay(DateOnly day, List<BookedTransaction> booked)
    {
        var inRange = day >= this.FirstDay;

        decimal inflow = 0;
        decimal outflow = 0;
        decimal investedOutflow = 0;

        foreach (var transaction in booked)
        {
            var (transactionInflow, transactionOutflow, transactionInvestedOutflow) = this.Book(transaction, inRange);

            inflow += transactionInflow;
            outflow += transactionOutflow;
            investedOutflow += transactionInvestedOutflow;

            if (inRange && transactionInflow > 0)
                this.inflows.Add(new HistoryInflow(day, transaction.Transaction.PortfolioId, transaction.OtherPortfolioId, transactionInflow));

            if (inRange && transactionOutflow > 0)
                this.outflows.Add(new HistoryOutflow(day, transaction.Transaction.PortfolioId, transaction.OtherPortfolioId, transactionOutflow));
        }

        var (previousValue, previousComplete) = (this.value, this.complete);

        this.peak = Math.Max(this.peak, previousValue);
        (this.value, this.complete) = this.Value(inRange);

        if (day == this.dayBefore)
            this.start = (this.deposits, this.withdrawals, this.invested, this.value);

        if (day <= this.dayBefore)
            return;

        // The day's return is cleared of its flows; a day with next to nothing to grow from or to end with, or valued
        // without a price, has none.
        var denominator = previousValue + inflow;
        var numerator = this.value + outflow;

        if (denominator > 0 && numerator > 0 && denominator >= this.peak * MinBaseShare && this.complete && previousComplete)
            this.timeWeighted *= (double)(numerator / denominator);

        if (inflow != outflow)
            this.flows.Add((day.DayNumber - this.dayBefore.DayNumber, inflow - outflow));

        this.periodOutflows += outflow;
        this.periodInvestedOutflows += investedOutflow;

        this.days.Add(new HistoryDay(
            day,
            this.value,
            this.deposits,
            this.withdrawals,
            this.invested,
            this.value - this.invested,
            this.periodOutflows,
            this.periodInvestedOutflows,
            this.timeWeighted - 1));
    }

    public History History(DateOnly to)
    {
        var length = to.DayNumber - this.dayBefore.DayNumber;
        var years = length / DaysInYear;
        var longerThanYear = length > DaysInYear;
        var moneyWeighted = MoneyWeightedRate(this.start.Value, this.flows, length, this.value);
        var period = new HistoryPeriod(
            this.FirstDay,
            to,
            this.deposits - this.start.Deposits,
            this.withdrawals - this.start.Withdrawals,
            this.value - this.start.Value - (this.invested - this.start.Invested),
            this.timeWeighted - 1,
            longerThanYear ? Math.Pow(this.timeWeighted, 1 / years) - 1 : null,
            moneyWeighted,
            longerThanYear && moneyWeighted is { } rate ? Math.Pow(1 + rate, 1 / years) - 1 : null);

        return new History(this.days, period, [.. this.withoutPrice.Select(ledger.AssetId)], this.unpairedTransfers, this.transferValues, this.inflows, this.outflows);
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

        var startAmount = (double)startValue;
        var endAmount = (double)endValue;
        var amounts = flows.Select(static flow => (double)flow.Flow).ToArray();
        var exponents = flows.Select(flow => (length - flow.Offset) / (double)length).ToArray();

        double Excess(double rate)
        {
            var grown = startAmount * (1 + rate);

            for (var flow = 0; flow < amounts.Length; flow++)
                grown += amounts[flow] * Math.Pow(1 + rate, exponents[flow]);

            return grown - endAmount;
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

    /// <summary>
    /// What a booked transaction brought into and took out of the selection, at its value of the day.
    /// </summary>
    private Flows Book(BookedTransaction booked, bool inRange)
    {
        var (transaction, market, costMoved, dust, otherPortfolioId, priced, _) = booked;

        if (transaction.Kind == TransactionKind.StockSplit || !portfolioIds.Contains(transaction.PortfolioId) || dust)
            return new Flows(0, 0, 0);

        var transfer = transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn;

        if (transfer)
            this.transferValues[transaction.Id] = priced ? market : null;

        if (transfer && otherPortfolioId is null && inRange && !transaction.Confirmed)
            this.unpairedTransfers.Add(transaction.Id);

        // A transfer within the selection changes nothing; an unpaired one is a deposit or a withdrawal at its value of the day.
        if (transfer && otherPortfolioId is { } other && portfolioIds.Contains(other))
            return new Flows(0, 0, 0);

        var (deposit, withdrawal, inflow, outflow, investedChange) = Change(transaction.Kind, market, costMoved, otherPortfolioId);

        this.deposits += deposit;
        this.withdrawals += withdrawal;
        this.invested += investedChange;

        return new Flows(inflow, outflow, outflow > 0 ? -investedChange : 0);
    }

    /// <summary>
    /// The investment change a booked transaction makes to the selection, at its value of the day: none for a split, dust,
    /// a transaction of another portfolio and a transfer within the selection.
    /// </summary>
    public static decimal InvestedChange(BookedTransaction booked, IReadOnlySet<Guid> portfolioIds)
    {
        var (transaction, market, costMoved, dust, otherPortfolioId, _, _) = booked;

        if (transaction.Kind == TransactionKind.StockSplit || !portfolioIds.Contains(transaction.PortfolioId) || dust)
            return 0;

        if (transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn && otherPortfolioId is { } other && portfolioIds.Contains(other))
            return 0;

        return Change(transaction.Kind, market, costMoved, otherPortfolioId).InvestedChange;
    }

    /// <summary>
    /// What a transaction into or out of the selection deposits, withdraws, brings, takes and invests.
    /// </summary>
    private static TransactionChange Change(TransactionKind kind, decimal market, decimal costMoved, Guid? otherPortfolioId)
    {
        return kind switch
        {
            TransactionKind.Deposit or TransactionKind.Vesting => new(market, 0m, market, 0m, market),
            TransactionKind.TransferIn when otherPortfolioId is null => new(market, 0m, market, 0m, market),
            TransactionKind.Withdrawal => new(0m, market, 0m, market, -market),
            TransactionKind.TransferOut when otherPortfolioId is null => new(0m, market, 0m, market, -market),
            TransactionKind.TransferIn => new(0m, 0m, market, 0m, costMoved),
            TransactionKind.TransferOut => new(0m, 0m, 0m, market, -costMoved),
            TransactionKind.Buy or TransactionKind.Sell or TransactionKind.CurrencyExchange or TransactionKind.Dividend
                or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.Interest or TransactionKind.StockSplit
                or TransactionKind.Reward or TransactionKind.Exchange => new(0m, 0m, 0m, 0m, 0m),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The value of the selection at the last booked day, and whether every asset it holds had a price; one without
    /// counts zero and is noted when <paramref name="noteWithoutPrice"/>.
    /// </summary>
    private Valuation Value(bool noteWithoutPrice)
    {
        decimal total = 0;
        var priced = true;

        foreach (var portfolio in this.portfolios)
        {
            var (portfolioValue, withoutPrice) = ledger.Valuation(portfolio);

            total += portfolioValue;

            if (withoutPrice.Count == 0)
                continue;

            priced = false;

            if (noteWithoutPrice)
                this.withoutPrice.UnionWith(withoutPrice);
        }

        return new Valuation(total, priced);
    }

    private readonly record struct TransactionChange(decimal Deposit, decimal Withdrawal, decimal Inflow, decimal Outflow, decimal InvestedChange);
}
