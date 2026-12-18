using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The dividends, interest and staking rewards a selection of portfolios received, by month and by asset, with a
/// forecast of the next 12 months.
/// </summary>
public static class Income
{
    private const decimal ExchangeTolerance = 0.01m;

    private const int YearMonths = 12;

    /// <summary>
    /// The income of the selected portfolios from <paramref name="from"/> to <paramref name="to"/>; <paramref name="from"/>
    /// defaults to the selection's first transaction. The forecast is there only where <paramref name="to"/> is
    /// <paramref name="today"/>.
    /// </summary>
    public static IncomeSet Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        DateOnly? from,
        DateOnly to,
        DateOnly today)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var firstDay = ledger.FirstDayOf(portfolioIds);
        var start = from ?? firstDay ?? to;
        var walk = new IncomeWalk(ledger, portfolioIds, to.AddMonths(-YearMonths).AddDays(1));

        if (ledger.FirstDay is { } firstBooked)
        {
            for (var day = firstBooked < start ? firstBooked : start; day <= to; day = day.AddDays(1))
                walk.BookDay(day, ledger.BookDay(day));
        }

        var payouts = walk.Payouts;
        var forecast = to == today ? IncomeForecast.Calculate(payouts, walk.Held, walk.SplitFactor, today) : null;
        var inRange = payouts.FindAll(payout => payout.Day >= start && payout.Day <= to);
        var net = inRange.Sum(static payout => payout.Net);
        var monthCount = MonthCount(start, to);
        var lastYear = Sum(payouts, to.AddMonths(-YearMonths), to);
        var previousYear = Sum(payouts, to.AddMonths(-2 * YearMonths), to.AddMonths(-YearMonths));
        var yearChange = firstDay is { } first && first <= to.AddMonths(-2 * YearMonths).AddDays(1) && previousYear != 0 ? (lastYear / previousYear) - 1 : (decimal?)null;
        var yield = firstDay is { } since && since <= to.AddMonths(-YearMonths).AddDays(1) && walk.AverageValue is > 0 and var value ? lastYear / value : (decimal?)null;

        return new IncomeSet(
            start,
            to,
            firstDay,
            net,
            inRange.Sum(static payout => payout.Tax),
            monthCount,
            monthCount > 0 ? net / monthCount : null,
            lastYear,
            yearChange,
            yield,
            forecast?.Months.Sum(static month => month.Dividends + month.Interest + month.Staking),
            [.. Months(payouts, firstDay, start, to), .. forecast?.Months ?? []],
            Rows(walk, inRange, payouts, forecast, to),
            inRange.Count(static payout => !payout.Priced));
    }

    /// <summary>
    /// The net income of the payouts after <paramref name="after"/> up to <paramref name="until"/>.
    /// </summary>
    private static decimal Sum(List<IncomePayout> payouts, DateOnly after, DateOnly until)
    {
        return payouts
            .Where(payout => payout.Day > after && payout.Day <= until)
            .Sum(static payout => payout.Net);
    }

    /// <summary>
    /// The months of the range, a cut month counted by its days.
    /// </summary>
    private static decimal MonthCount(DateOnly from, DateOnly to)
    {
        decimal count = 0;

        for (var month = new DateOnly(from.Year, from.Month, 1); month <= to; month = month.AddMonths(1))
        {
            var last = month.AddMonths(1).AddDays(-1);
            var first = from > month ? from : month;
            var end = to < last ? to : last;

            count += (decimal)(end.DayNumber - first.DayNumber + 1) / last.Day;
        }

        return count;
    }

    private static List<IncomeMonth> Months(List<IncomePayout> payouts, DateOnly? firstDay, DateOnly from, DateOnly to)
    {
        var months = new List<IncomeMonth>();

        for (var month = new DateOnly(from.Year, from.Month, 1); month <= to; month = month.AddMonths(1))
        {
            var last = month.AddMonths(1).AddDays(-1);
            var first = from > month ? from : month;
            var end = to < last ? to : last;
            var within = payouts.FindAll(payout => payout.Day >= first && payout.Day <= end);

            // A month has an average once it is over and the selection existed 11 whole months before it.
            var averaged = last <= to && firstDay is { } since && since < month.AddMonths(-YearMonths + 2);
            decimal? average = averaged ? Sum(payouts, month.AddMonths(-YearMonths + 1).AddDays(-1), last) / YearMonths : null;

            months.Add(new IncomeMonth(
                first,
                end,
                Forecast: false,
                Of(within, IncomeKind.Dividend),
                Of(within, IncomeKind.Interest),
                Of(within, IncomeKind.Staking),
                within.Sum(static payout => payout.Tax),
                average));
        }

        return months;
    }

    private static decimal Of(List<IncomePayout> payouts, IncomeKind kind)
    {
        return payouts
            .Where(payout => payout.Kind == kind)
            .Sum(static payout => payout.Net);
    }

    /// <summary>
    /// A row for each kind and asset with a payout in the range or a forecast, by the income, then the key.
    /// </summary>
    private static List<IncomeRow> Rows(IncomeWalk walk, List<IncomePayout> inRange, List<IncomePayout> payouts, IncomeForecastSet? forecast, DateOnly to)
    {
        var keys = inRange
            .Select(static payout => payout.Key)
            .Concat(forecast?.Rows.Keys ?? [])
            .Distinct(StringComparer.Ordinal);

        var rows = keys.Select(key =>
        {
            var own = inRange.FindAll(payout => string.Equals(payout.Key, key, StringComparison.Ordinal));
            var any = payouts.Find(payout => string.Equals(payout.Key, key, StringComparison.Ordinal))!;
            var lastYear = Sum(payouts.FindAll(payout => string.Equals(payout.Key, key, StringComparison.Ordinal)), to.AddMonths(-YearMonths), to);
            var cost = any is { Kind: not IncomeKind.Interest, AssetKey: { } assetKey } ? walk.Cost(assetKey) : 0;

            return new IncomeRow(
                key,
                any.Kind,
                any.AssetKey,
                any.AssetKey is { } named ? walk.Named(named) : null,
                [.. own.Select(static payout => payout.PortfolioId).Distinct()],
                own.Select(static payout => payout.Day).Distinct().Count(),
                own.Sum(static payout => payout.Tax),
                own.Sum(static payout => payout.Net),
                own.Count > 0 ? own.Max(static payout => payout.Day) : null,
                cost > 0 ? lastYear / cost : null,
                forecast?.Rows.GetValueOrDefault(key));
        });

        return
        [
            .. rows
                .OrderByDescending(static row => row.Net)
                .ThenBy(static row => row.Key, StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// Walks the ledger day by day: collects the payouts of the selected portfolios, the split factor of each asset and
    /// the average value of the selection from <c>valuedFrom</c>.
    /// </summary>
    private sealed class IncomeWalk
    {
        private readonly InvestmentLedger ledger;

        private readonly IReadOnlySet<Guid> portfolioIds;

        private readonly List<int> portfolios;

        private readonly string[] keys;

        private readonly Dictionary<string, List<int>> assetsOfKey = [with(StringComparer.Ordinal)];

        private readonly Dictionary<string, decimal> splitFactors = [with(StringComparer.Ordinal)];

        private readonly DateOnly valuedFrom;

        private decimal valueSum;

        private int valuedDays;

        public IncomeWalk(InvestmentLedger ledger, IReadOnlySet<Guid> portfolioIds, DateOnly valuedFrom)
        {
            this.ledger = ledger;
            this.portfolioIds = portfolioIds;
            this.portfolios = ledger.PortfolioIndexes(portfolioIds);
            this.valuedFrom = valuedFrom;
            this.keys = new string[ledger.AssetCount];

            for (var asset = 0; asset < ledger.AssetCount; asset++)
            {
                var key = AssetKey.Of(ledger.Asset(asset));

                this.keys[asset] = key;

                if (!this.assetsOfKey.TryGetValue(key, out var same))
                {
                    same = [];
                    this.assetsOfKey[key] = same;
                }

                same.Add(asset);
            }
        }

        public List<IncomePayout> Payouts { get; } = [];

        public decimal? AverageValue => this.valuedDays > 0 ? this.valueSum / this.valuedDays : null;

        public void BookDay(DateOnly day, List<BookedTransaction> booked)
        {
            var selected = booked.FindAll(transaction => this.portfolioIds.Contains(transaction.Transaction.PortfolioId));

            foreach (var transaction in selected)
            {
                if (transaction.Transaction.Kind != TransactionKind.StockSplit && this.Payout(transaction) is { } payout)
                    this.Payouts.Add(payout);
            }

            this.Split(selected);

            if (day < this.valuedFrom)
                return;

            foreach (var portfolio in this.portfolios)
                this.valueSum += this.ledger.Valuation(portfolio).Value;

            this.valuedDays++;
        }

        /// <summary>
        /// The pieces of the asset the selected portfolios hold at the end of the last booked day.
        /// </summary>
        public decimal Held(string assetKey)
        {
            return this.Holdings(assetKey).Sum(static holding => holding.Quantity);
        }

        /// <summary>
        /// The cost of the pieces of the asset the selected portfolios hold at the end of the last booked day.
        /// </summary>
        public decimal Cost(string assetKey)
        {
            return this.Holdings(assetKey).Sum(static holding => holding.Cost);
        }

        public decimal SplitFactor(string assetKey)
        {
            return this.splitFactors.GetValueOrDefault(assetKey, 1);
        }

        /// <summary>
        /// The first asset of the key with a name.
        /// </summary>
        public HistoryAsset Named(string assetKey)
        {
            var same = this.assetsOfKey[assetKey].ConvertAll(this.ledger.Asset);

            return same.Find(static asset => asset.Name is not null) ?? same[0];
        }

        private IEnumerable<HoldingState> Holdings(string assetKey)
        {
            if (!this.assetsOfKey.TryGetValue(assetKey, out var same))
                return [];

            return this.portfolios.SelectMany(portfolio => same.Select(asset => this.ledger.Holding(portfolio, asset)));
        }

        /// <summary>
        /// The splits of a day multiply the factor of each asset by the pieces held before the day and split over the
        /// pieces held before the day, as if the day split before its trades.
        /// </summary>
        private void Split(List<BookedTransaction> selected)
        {
            var split = selected
                .FindAll(static transaction => transaction.Transaction.Kind == TransactionKind.StockSplit)
                .SelectMany(static transaction => transaction.Entries)
                .GroupBy(entry => this.keys[entry.Asset], StringComparer.Ordinal);

            foreach (var group in split)
            {
                var changed = selected
                    .SelectMany(static transaction => transaction.Entries)
                    .Where(entry => string.Equals(this.keys[entry.Asset], group.Key, StringComparison.Ordinal))
                    .Sum(static entry => entry.Quantity);
                var before = this.Held(group.Key) - changed;
                var after = before + group.Sum(static entry => entry.Quantity);

                if (before > 0 && after > 0)
                    this.splitFactors[group.Key] = this.SplitFactor(group.Key) * after / before;
            }
        }

        private IncomePayout? Payout(BookedTransaction booked)
        {
            var transaction = booked.Transaction;
            var kind = transaction.Kind switch
            {
                TransactionKind.Dividend => IncomeKind.Dividend,
                TransactionKind.Interest => IncomeKind.Interest,
                TransactionKind.StakingReward => IncomeKind.Staking,
                TransactionKind.Deposit or TransactionKind.Withdrawal or TransactionKind.Buy or TransactionKind.Sell or TransactionKind.CurrencyExchange
                    or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.TransferOut or TransactionKind.TransferIn
                    or TransactionKind.StockSplit or TransactionKind.Reward or TransactionKind.Exchange or TransactionKind.Vesting => (IncomeKind?)null,
                _ => throw new UnreachableException(),
            };

            if (kind is not { } known || booked.Entries.Count == 0)
                return null;

            var net = booked.Entries.Sum(static entry => Math.Sign(entry.Quantity) * entry.Market);
            var priced = booked.Entries.TrueForAll(entry => this.ledger.CzkPrice(entry.Asset) is not null);

            var assetKey = known switch
            {
                IncomeKind.Dividend => transaction.SubjectAssetId is { } subjectId && this.ledger.IndexOf(subjectId) is { } subject ? this.keys[subject] : null,
                IncomeKind.Interest or IncomeKind.Staking => this.keys[booked.Entries[0].Asset],
                _ => throw new UnreachableException(),
            };

            var key = assetKey is null ? $"{known}" : $"{known}:{assetKey}";
            var held = known == IncomeKind.Dividend && assetKey is not null ? this.Held(assetKey) : 0;

            return new IncomePayout(
                transaction.Day,
                known,
                key,
                assetKey,
                transaction.PortfolioId,
                net,
                known == IncomeKind.Dividend ? this.Tax(booked, net) : 0,
                held,
                assetKey is null ? 1 : this.SplitFactor(assetKey),
                priced);
        }

        /// <summary>
        /// The gross amount minus the net in CZK; where the gross is in another currency than the cash, a difference
        /// within the tolerance or below zero is the exchange and the tax is zero.
        /// </summary>
        private decimal Tax(BookedTransaction booked, decimal net)
        {
            var transaction = booked.Transaction;

            if (transaction is not { GrossAmount: { } gross, GrossAssetId: { } grossAssetId }
                || this.ledger.IndexOf(grossAssetId) is not { } grossAsset
                || this.ledger.CzkPrice(grossAsset) is not { } rate)
            {
                return 0;
            }

            var cash = booked.Entries.Find(entry => this.ledger.Asset(entry.Asset).Kind == AssetKind.Currency);

            if (cash != default && cash.Asset == grossAsset)
                return (gross - cash.Quantity) * rate;

            var grossCzk = gross * rate;
            var tax = grossCzk - net;

            return tax > grossCzk * ExchangeTolerance ? tax : 0;
        }
    }
}
