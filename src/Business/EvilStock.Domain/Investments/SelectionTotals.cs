using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The totals and the indicators of one selection of portfolios from its first day, taken from the ledger's booked days.
/// </summary>
internal sealed class SelectionTotals(InvestmentLedger ledger, IReadOnlySet<Guid> portfolioIds, DateOnly firstDay)
{
    // A day whose base is below this share of the highest earlier value has no return.
    private const decimal MinBaseShare = 0.01m;

    private readonly List<int> portfolios = ledger.PortfolioIndexes(portfolioIds);

    private readonly DateOnly dayBefore = firstDay.AddDays(-1);

    // A range from the selection's first transaction counts its profit as the total does.
    private readonly bool fromStart = ledger.FirstDayOf(portfolioIds) is not { } first || firstDay <= first;

    // The returns count no days before the selection's first transaction.
    private readonly DateOnly returnDayBefore = ledger.FirstDayOf(portfolioIds) is { } opening && opening > firstDay
        ? opening.AddDays(-1)
        : firstDay.AddDays(-1);

    private readonly List<Guid> unpairedTransfers = [];

    private readonly SortedSet<int> withoutPrice = [];

    private readonly List<DayFlow> flows = [];

    private readonly List<HistoryDay> days = [];

    private readonly List<HistoryInflow> inflows = [];

    private readonly List<HistoryOutflow> outflows = [];

    private decimal periodOutflows;

    private decimal periodInvestedOutflows;

    private decimal periodNetFlows;

    private decimal deposits;

    private decimal withdrawals;

    private decimal invested;

    // Before the first booked day everything is zero.
    private (decimal Deposits, decimal Withdrawals, decimal Invested, decimal Value) start;

    private decimal value;

    // The quantities of the assets held without a price, by asset.
    private Dictionary<int, decimal> unpriced = [];

    private decimal peak;

    // The highest value of the period, from its start value.
    private readonly ValuePeak periodPeak = new();

    private double timeWeighted = 1;

    public DateOnly FirstDay { get; } = firstDay;

    /// <summary>
    /// Takes a day the ledger booked. An unpaired transfer is counted and an asset without a price noted only from the
    /// first day.
    /// </summary>
    public void BookDay(DateOnly day, List<BookedTransaction> booked)
    {
        var inRange = day >= this.FirstDay;
        var (inflow, outflow, investedOutflow, counted) = this.BookTransactions(day, booked, inRange);

        var tradedUnpriced = booked.Exists(this.MovesUnpriced);
        var (previousValue, previousUnpriced) = (this.value, this.unpriced);

        (this.value, this.unpriced) = this.Value(inRange);

        // What has no price counts zero on both days, so the day's return holds unless the day trades it, changes its
        // quantity or gives it its first price.
        var unpricedChanged = tradedUnpriced || !SameHoldings(previousUnpriced, this.unpriced);

        var dayPeak = Math.Max(this.peak, previousValue);
        this.peak = this.LoweredPeak(dayPeak, outflow, unpricedChanged);

        if (day == this.dayBefore)
            this.start = (this.deposits, this.withdrawals, this.invested, this.value);

        if (day <= this.dayBefore)
        {
            this.periodPeak.Start(this.value);

            return;
        }

        this.periodPeak.Add(this.value, outflow - inflow);

        // The day's return is cleared of its flows; a day with next to nothing to grow from or to end with, or with a
        // change of what has no price, has none.
        var denominator = previousValue + inflow;
        var numerator = this.value + outflow;

        if (denominator > 0 && numerator > 0 && denominator >= dayPeak * MinBaseShare && !unpricedChanged)
            this.timeWeighted *= (double)(numerator / denominator);

        this.AddFlow(day, inflow - outflow);

        this.periodOutflows += outflow;
        this.periodInvestedOutflows += investedOutflow;
        this.periodNetFlows += counted;

        this.days.Add(new HistoryDay(
            day,
            this.value,
            this.deposits,
            this.withdrawals,
            this.invested,
            this.value - this.invested,
            this.periodOutflows,
            this.periodInvestedOutflows,
            this.PeriodProfit(),
            this.timeWeighted - 1));
    }

    /// <summary>
    /// Whether the transaction moves an asset without a price into, out of or within a portfolio of the selection; a
    /// transfer within the selection moves nothing.
    /// </summary>
    private bool MovesUnpriced(BookedTransaction booked)
    {
        var transaction = booked.Transaction;

        if (!portfolioIds.Contains(transaction.PortfolioId))
            return false;

        if (transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn && booked.OtherPortfolioId is { } other && portfolioIds.Contains(other))
            return false;

        return booked.Entries.Exists(entry => ledger.CzkPrice(entry.Asset) is null);
    }

    /// <summary>
    /// The day's net flow for the money-weighted return: what comes in counts from the start of the day, what goes out
    /// until its end, as in the day's return.
    /// </summary>
    private void AddFlow(DateOnly day, decimal net)
    {
        if (net == 0)
            return;

        var offset = day.DayNumber - this.returnDayBefore.DayNumber;

        this.flows.Add(new DayFlow(net > 0 ? offset - 1 : offset, net));
    }

    /// <summary>
    /// The flows of the day's transactions; each flow of the range is listed.
    /// </summary>
    private Flows BookTransactions(DateOnly day, List<BookedTransaction> booked, bool inRange)
    {
        decimal inflow = 0;
        decimal outflow = 0;
        decimal investedOutflow = 0;
        decimal counted = 0;

        foreach (var transaction in booked)
        {
            var booking = this.Book(transaction, inRange);

            inflow += booking.Inflow;
            outflow += booking.Outflow;
            investedOutflow += booking.InvestedOutflow;
            counted += booking.Counted;

            if (inRange && booking.Inflow > 0)
                this.inflows.Add(new HistoryInflow(day, transaction.Transaction.PortfolioId, transaction.OtherPortfolioId, booking.Inflow));

            if (inRange && booking.Outflow > 0)
                this.outflows.Add(new HistoryOutflow(day, transaction.Transaction.PortfolioId, transaction.OtherPortfolioId, booking.Outflow));
        }

        return new Flows(inflow, outflow, investedOutflow, counted);
    }

    /// <summary>
    /// The highest value after the day, lowered by an outflow in the share it took of the priced selection, at most
    /// to <see cref="MinBaseShare"/> of itself; not on a day that changes what has no price.
    /// </summary>
    private decimal LoweredPeak(decimal peak, decimal outflow, bool unpricedChanged)
    {
        if (outflow <= 0 || unpricedChanged || this.value + outflow <= 0)
            return peak;

        return Math.Max(peak * this.value / (this.value + outflow), peak * MinBaseShare);
    }

    /// <summary>
    /// The change of the value minus the flows of the range at their value of the day; from the selection's first
    /// transaction, the change of the value minus the change of the invested amount.
    /// </summary>
    private decimal PeriodProfit()
    {
        var counted = this.fromStart ? this.invested - this.start.Invested : this.periodNetFlows;

        return this.value - this.start.Value - counted;
    }

    public History History(DateOnly to)
    {
        var length = to.DayNumber - this.returnDayBefore.DayNumber;
        var moneyWeighted = this.periodPeak.Emptied(this.value) ? null : MoneyWeightedReturn.Rate(this.start.Value, this.flows, length, this.value);
        var period = new HistoryPeriod(
            this.FirstDay,
            to,
            this.start.Value,
            this.deposits - this.start.Deposits,
            this.withdrawals - this.start.Withdrawals,
            this.PeriodProfit(),
            this.timeWeighted - 1,
            AnnualReturn.OrDefault(this.timeWeighted - 1, this.returnDayBefore, to),
            moneyWeighted,
            moneyWeighted is { } rate ? AnnualReturn.OrDefault(rate, this.returnDayBefore, to) : null);

        return new History(this.days, period, this.withoutPrice.Select(ledger.AssetId).ToArray(), this.unpairedTransfers, this.inflows, this.outflows, this.Held(), this.HeldWithoutPrice());
    }

    /// <summary>
    /// The assets the selection holds at the last booked day.
    /// </summary>
    private Guid[] Held()
    {
        return this.portfolios
            .SelectMany(portfolio => ledger.Assets(portfolio).Where(asset => ledger.Holding(portfolio, asset).Quantity != 0))
            .Distinct()
            .Order()
            .Select(ledger.AssetId)
            .ToArray();
    }

    /// <summary>
    /// What a booked transaction brought into and took out of the selection, at its value of the day.
    /// </summary>
    private Flows Book(BookedTransaction booked, bool inRange)
    {
        var (transaction, market, costMoved, dust, otherPortfolioId, priced, _) = booked;

        if (transaction.Kind == TransactionKind.StockSplit || !portfolioIds.Contains(transaction.PortfolioId) || dust)
            return new Flows(0, 0, 0, 0);

        var transfer = transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn;

        if (transfer && otherPortfolioId is null && inRange && !transaction.Confirmed)
            this.unpairedTransfers.Add(transaction.Id);

        // A transfer within the selection changes nothing; an unpaired one is a deposit or a withdrawal at its value of the day.
        if (transfer && otherPortfolioId is { } other && portfolioIds.Contains(other))
            return new Flows(0, 0, 0, 0);

        var (deposit, withdrawal, inflow, outflow, investedChange) = Change(transaction.Kind, market, costMoved, otherPortfolioId);

        this.deposits += deposit;
        this.withdrawals += withdrawal;
        this.invested += investedChange;

        var counted = transfer && otherPortfolioId is not null && !priced ? this.CountedAtCostWithoutPrice(booked) : inflow - outflow;

        return new Flows(inflow, outflow, outflow > 0 ? -investedChange : 0, counted);
    }

    /// <summary>
    /// A paired transfer's flow with each entry without a price at its cost and the others at their value of the day.
    /// </summary>
    private decimal CountedAtCostWithoutPrice(BookedTransaction booked)
    {
        return booked.Entries.Sum(entry => Math.Sign(entry.Quantity) * (ledger.CzkPrice(entry.Asset) is null ? Math.Abs(entry.Cost) : entry.Market));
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
                or TransactionKind.Reward or TransactionKind.StakingReward or TransactionKind.Exchange => new(0m, 0m, 0m, 0m, 0m),
            _ => throw new UnreachableException(),
        };
    }

    private Guid[] HeldWithoutPrice()
    {
        return this.portfolios
            .SelectMany(portfolio => ledger.Valuation(portfolio).WithoutPrice)
            .Distinct()
            .Order()
            .Select(ledger.AssetId)
            .ToArray();
    }

    /// <summary>
    /// The value of the selection at the last booked day and the quantities of what it holds without a price, which
    /// counts zero and is noted when <paramref name="noteWithoutPrice"/>.
    /// </summary>
    private Valuation Value(bool noteWithoutPrice)
    {
        decimal total = 0;
        var quantities = new Dictionary<int, decimal>();

        foreach (var portfolio in this.portfolios)
        {
            var (portfolioValue, withoutPrice) = ledger.Valuation(portfolio);

            total += portfolioValue;

            foreach (var asset in withoutPrice)
                quantities[asset] = quantities.GetValueOrDefault(asset) + ledger.Holding(portfolio, asset).Quantity;

            if (noteWithoutPrice)
                this.withoutPrice.UnionWith(withoutPrice);
        }

        return new Valuation(total, quantities);
    }

    private static bool SameHoldings(Dictionary<int, decimal> before, Dictionary<int, decimal> after)
    {
        return before.Count == after.Count
            && before.All(pair => after.TryGetValue(pair.Key, out var quantity) && quantity == pair.Value);
    }

    private readonly record struct TransactionChange(decimal Deposit, decimal Withdrawal, decimal Inflow, decimal Outflow, decimal InvestedChange);
}
