using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// The indicators of a selection of a <see cref="ReferenceLedger"/> from a day to the world's last one.
/// </summary>
internal sealed class ReferenceSelection
{
    // SDD-005: a day whose base is below this share of the highest earlier value has no return.
    private const decimal MinBaseShare = 0.01m;

    private readonly ReferenceLedger ledger;

    private readonly IReadOnlySet<Guid> portfolioIds;

    private readonly List<ReferenceDay> days = [];

    private readonly List<ReferenceFlow> flows = [];

    private readonly HashSet<Guid> withoutPrice = [];

    private readonly Dictionary<string, decimal> exchangeEffects = [with(StringComparer.Ordinal)];

    private decimal deposits;

    private decimal withdrawals;

    private decimal invested;

    private decimal highest;

    // The highest value lowered by each net outflow in its share.
    private decimal remaining;

    public ReferenceSelection(ReferenceLedger ledger, RandomWorld world, IReadOnlySet<Guid> portfolioIds, DateOnly? from)
    {
        this.ledger = ledger;
        this.portfolioIds = portfolioIds;
        this.FirstTransactionDay = world.Transactions.Where(transaction => portfolioIds.Contains(transaction.PortfolioId)).Min(static transaction => transaction.Day);
        this.From = from ?? this.FirstTransactionDay;
        this.To = world.Last;
        this.Calculate();
    }

    public DateOnly FirstTransactionDay { get; }

    public DateOnly From { get; }

    public DateOnly To { get; }

    /// <summary>
    /// The day before the first day the returns count: no day before the selection's first transaction.
    /// </summary>
    public DateOnly ReturnDayBefore => (this.From > this.FirstTransactionDay ? this.From : this.FirstTransactionDay).AddDays(-1);

    public decimal StartValue { get; private set; }

    public decimal Income { get; private set; }

    /// <summary>
    /// Whether outflows left less than one percent of the period's highest value.
    /// </summary>
    public bool Emptied => this.Days[^1].Value < this.highest * 0.01m && this.Days[^1].Value >= this.remaining * 0.01m;

    public IReadOnlySet<Guid> WithoutPrice => this.withoutPrice;

    public IReadOnlyList<ReferenceDay> Days => this.days;

    public IReadOnlyList<ReferenceFlow> Flows => this.flows;

    public IReadOnlyDictionary<string, decimal> ExchangeEffects => this.exchangeEffects;

    /// <summary>
    /// The quantity, the cost and the value at the last day of each asset a selected portfolio ever held.
    /// </summary>
    public IReadOnlyDictionary<(Guid PortfolioId, Guid AssetId), ReferenceHolding> Holdings()
    {
        var last = this.ledger[this.To];

        return last.Quantities
            .Where(pair => this.portfolioIds.Contains(pair.Key.PortfolioId))
            .ToDictionary(
                static pair => pair.Key,
                pair => new ReferenceHolding(pair.Value, last.Costs.GetValueOrDefault(pair.Key), pair.Value * last.Rates.GetValueOrDefault(pair.Key.AssetId)));
    }

    private void Calculate()
    {
        var dayBefore = this.From.AddDays(-1);
        var fromStart = this.From <= this.FirstTransactionDay;
        decimal startInvested = 0;
        decimal previousValue = 0;
        decimal peak = 0;
        decimal netFlows = 0;
        double timeWeighted = 1;
        var unpriced = new Dictionary<Guid, decimal>();

        var first = this.FirstTransactionDay < dayBefore ? this.FirstTransactionDay : dayBefore;

        for (var day = first; day <= this.To; day = day.AddDays(1))
        {
            var state = this.ledger[day];
            var (inflow, outflow) = this.Move(state);

            var value = state.Quantities
                .Where(pair => this.portfolioIds.Contains(pair.Key.PortfolioId))
                .Sum(pair => pair.Value * state.Rates.GetValueOrDefault(pair.Key.AssetId));
            var previousUnpriced = unpriced;

            unpriced = this.Unpriced(state);

            var tradedUnpriced = state.Bookings.Any(booking => this.portfolioIds.Contains(booking.PortfolioId)
                && !(booking.OtherPortfolioId is { } other && this.portfolioIds.Contains(other))
                && booking.Assets.Any(assetId => !state.Rates.ContainsKey(assetId)));
            var unpricedChanged = tradedUnpriced || !unpriced.OrderBy(static pair => pair.Key).SequenceEqual(previousUnpriced.OrderBy(static pair => pair.Key));
            var dayPeak = Math.Max(peak, previousValue);

            peak = outflow > 0 && !unpricedChanged && value + outflow > 0 ? Math.Max(dayPeak * value / (value + outflow), dayPeak * MinBaseShare) : dayPeak;

            if (day == dayBefore)
                (this.StartValue, startInvested, this.highest, this.remaining) = (value, this.invested, value, value);

            if (day >= this.From)
            {
                if (outflow > inflow && value > inflow - outflow)
                    this.remaining *= Math.Max(value, 0) / (value + outflow - inflow);

                (this.highest, this.remaining) = (Math.Max(this.highest, value), Math.Max(this.remaining, value));

                if (previousValue + inflow > 0 && value + outflow > 0 && previousValue + inflow >= dayPeak * MinBaseShare && !unpricedChanged)
                    timeWeighted *= (double)((value + outflow) / (previousValue + inflow));

                this.AddFlow(day.DayNumber - this.ReturnDayBefore.DayNumber, inflow - outflow);
                netFlows += inflow - outflow;
                this.CountEffects(state);
                this.withoutPrice.UnionWith(unpriced.Keys);

                var periodProfit = value - this.StartValue - (fromStart ? this.invested - startInvested : netFlows);

                this.days.Add(new ReferenceDay(day, value, this.invested, this.deposits, this.withdrawals, periodProfit, timeWeighted - 1));
            }

            previousValue = value;
        }
    }

    /// <summary>
    /// Adds the day's flows to the sums; returns what entered and what left the selection.
    /// </summary>
    private (decimal Inflow, decimal Outflow) Move(ReferenceLedgerDay state)
    {
        decimal inflow = 0;
        decimal outflow = 0;

        foreach (var booking in state.Bookings.Where(booking => this.portfolioIds.Contains(booking.PortfolioId)))
        {
            var internalTransfer = booking.OtherPortfolioId is { } other && this.portfolioIds.Contains(other);

            if (booking.Kind == TransactionKind.Deposit)
                (this.deposits, this.invested, inflow) = (this.deposits + booking.Market, this.invested + booking.Market, inflow + booking.Market);
            else if (booking.Kind == TransactionKind.Withdrawal)
                (this.withdrawals, this.invested, outflow) = (this.withdrawals + booking.Market, this.invested - booking.Market, outflow + booking.Market);
            else if (booking.Kind == TransactionKind.TransferIn && !internalTransfer)
                (this.invested, inflow) = (this.invested + booking.CostMoved, inflow + booking.Market);
            else if (booking.Kind == TransactionKind.TransferOut && !internalTransfer)
                (this.invested, outflow) = (this.invested - booking.CostMoved, outflow + booking.Market);
        }

        return (inflow, outflow);
    }

    /// <summary>
    /// The quantities the selection holds of the assets without a price.
    /// </summary>
    private Dictionary<Guid, decimal> Unpriced(ReferenceLedgerDay state)
    {
        return state.Quantities
            .Where(pair => this.portfolioIds.Contains(pair.Key.PortfolioId) && pair.Value != 0 && !state.Rates.ContainsKey(pair.Key.AssetId))
            .GroupBy(static pair => pair.Key.AssetId)
            .ToDictionary(static group => group.Key, static group => group.Sum(static pair => pair.Value));
    }

    /// <summary>
    /// A day's net inflow counts from the start of the day, a net outflow until its end.
    /// </summary>
    private void AddFlow(int day, decimal net)
    {
        if (net != 0)
            this.flows.Add(new ReferenceFlow(net > 0 ? day - 1 : day, net));
    }

    /// <summary>
    /// The income and fees of the day, and the effect of the ČNB rate on what a foreign currency outside crypto held
    /// overnight.
    /// </summary>
    private void CountEffects(ReferenceLedgerDay state)
    {
        this.Income += state.Bookings.Where(booking => this.portfolioIds.Contains(booking.PortfolioId)).Sum(static booking => booking.Income);

        foreach (var ((portfolioId, assetId), quantity) in state.Overnight)
        {
            var asset = this.ledger.Asset(assetId);

            if (!this.portfolioIds.Contains(portfolioId) || quantity == 0 || asset.Kind == AssetKind.Crypto || asset.QuoteAssetId is null)
                continue;

            var currency = asset.Kind == AssetKind.Currency ? asset : this.ledger.Asset(asset.QuoteAssetId.Value);

            if (currency.QuoteAssetId is null)
                continue;

            var price = asset.Kind == AssetKind.Currency ? 1 : state.Closes[assetId];
            var effect = quantity * price * (state.Rates[currency.Id] - state.PreviousRates[currency.Id]);

            this.exchangeEffects[currency.Symbol] = this.exchangeEffects.GetValueOrDefault(currency.Symbol) + effect;
        }
    }
}
