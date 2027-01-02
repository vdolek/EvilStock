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

    private readonly Dictionary<string, decimal> exchangeEffects = [with(StringComparer.Ordinal)];

    private decimal deposits;

    private decimal withdrawals;

    private decimal invested;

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

    public decimal StartValue { get; private set; }

    public decimal Income { get; private set; }

    public decimal HighestValue { get; private set; }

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
                pair => new ReferenceHolding(pair.Value, last.Costs.GetValueOrDefault(pair.Key), pair.Value * last.Rates[pair.Key.AssetId]));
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

        var first = this.FirstTransactionDay < dayBefore ? this.FirstTransactionDay : dayBefore;

        for (var day = first; day <= this.To; day = day.AddDays(1))
        {
            var state = this.ledger[day];
            var (inflow, outflow) = this.Move(state);

            var value = state.Quantities
                .Where(pair => this.portfolioIds.Contains(pair.Key.PortfolioId))
                .Sum(pair => pair.Value * state.Rates[pair.Key.AssetId]);
            var dayPeak = Math.Max(peak, previousValue);

            peak = outflow > 0 && value + outflow > 0 ? Math.Max(dayPeak * value / (value + outflow), dayPeak * MinBaseShare) : dayPeak;
            this.HighestValue = Math.Max(this.HighestValue, value);

            if (day == dayBefore)
                (this.StartValue, startInvested) = (value, this.invested);

            if (day >= this.From)
            {
                if (previousValue + inflow > 0 && value + outflow > 0 && previousValue + inflow >= dayPeak * MinBaseShare)
                    timeWeighted *= (double)((value + outflow) / (previousValue + inflow));

                this.AddFlows(day.DayNumber - dayBefore.DayNumber, inflow, outflow);
                netFlows += inflow - outflow;
                this.CountEffects(state);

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
    /// A day's flows count from the end of the day.
    /// </summary>
    private void AddFlows(int day, decimal inflow, decimal outflow)
    {
        if (inflow != outflow)
            this.flows.Add(new ReferenceFlow(day, inflow - outflow));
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
