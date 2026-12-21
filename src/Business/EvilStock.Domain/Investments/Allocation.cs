namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value of a selection of portfolios split into parts, at the end of a range and day by day within it.
/// </summary>
public static class Allocation
{
    /// <summary>
    /// The number of parts that carry their days; the rest are summed into one.
    /// </summary>
    public const int SeriesLimit = 8;

    /// <summary>
    /// Splits the value of the selected portfolios by the key of each asset they hold, from <paramref name="from"/> to
    /// <paramref name="to"/>; <paramref name="from"/> defaults to the selection's first transaction.
    /// </summary>
    public static AllocationSet ByAssets(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        Func<HistoryAsset, string> key,
        DateOnly? from,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var keys = assets.Select(key).ToArray();
        var named = new Dictionary<string, HistoryAsset>(StringComparer.Ordinal);

        foreach (var asset in assets)
        {
            var assetKey = keys[ledger.IndexOf(asset.Id)!.Value];

            if (!named.TryGetValue(assetKey, out var known) || (known.Name is null && asset.Name is not null))
                named[assetKey] = asset;
        }

        var selected = ledger.PortfolioIndexes(portfolioIds);

        void Split(AllocationSeries series)
        {
            foreach (var portfolio in selected)
            {
                foreach (var asset in ledger.Assets(portfolio))
                {
                    var holding = ledger.Holding(portfolio, asset);

                    if (holding.Quantity != 0 && holding.Price is { } price)
                        series.Add(keys[asset], holding.Quantity * price);
                }
            }
        }

        return Calculate(ledger, portfolioIds, from, to, disjoint: true, Split, named, effects: null);
    }

    /// <summary>
    /// Splits the value of the selected portfolios by the currency of each asset they hold, every coin in one part, and
    /// their profit over the range by currency part.
    /// </summary>
    public static CurrencyAllocation ByCurrencies(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        DateOnly? from,
        DateOnly to)
    {
        var byId = assets.ToDictionary(static asset => asset.Id);
        var keys = assets.Select(asset => AssetCurrency.Key(asset, byId)).ToArray();
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var effects = new CurrencyEffects(ledger, portfolioIds, keys, from);
        var named = assets
            .Where(static asset => asset.Kind == AssetKind.Currency)
            .GroupBy(static asset => asset.Symbol, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.First(), StringComparer.Ordinal);
        var selected = ledger.PortfolioIndexes(portfolioIds);

        void Split(AllocationSeries series)
        {
            foreach (var portfolio in selected)
            {
                foreach (var asset in ledger.Assets(portfolio))
                {
                    var holding = ledger.Holding(portfolio, asset);

                    if (holding.Quantity != 0 && holding.Price is { } price && keys[asset] is { } key)
                        series.Add(key, holding.Quantity * price);
                }
            }
        }

        var set = Calculate(ledger, portfolioIds, from, to, disjoint: true, Split, named, effects);

        return new CurrencyAllocation(set, effects.Result(set.Parts.Select(static part => part.Key).ToArray()));
    }

    /// <summary>
    /// Splits the value of the selected portfolios into the groups; a portfolio of several groups counts in each, and
    /// only selected portfolios count.
    /// </summary>
    public static AllocationSet ByPortfolios(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        IReadOnlyList<AllocationGroup> groups,
        DateOnly? from,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var members = groups
            .Select(group => (group.Key, Portfolios: ledger.PortfolioIndexes(group.PortfolioIds.Where(portfolioIds.Contains).ToHashSet())))
            .ToList();
        var counted = new HashSet<Guid>();
        var disjoint = groups
            .SelectMany(group => group.PortfolioIds.Where(portfolioIds.Contains))
            .All(counted.Add);

        void Split(AllocationSeries series)
        {
            foreach (var (groupKey, portfolios) in members)
            {
                foreach (var portfolio in portfolios)
                    series.Add(groupKey, ledger.Valuation(portfolio).Value);
            }
        }

        return Calculate(ledger, portfolioIds, from, to, disjoint, Split, named: null, effects: null);
    }

    private static AllocationSet Calculate(
        InvestmentLedger ledger,
        IReadOnlySet<Guid> portfolioIds,
        DateOnly? from,
        DateOnly to,
        bool disjoint,
        Action<AllocationSeries> split,
        Dictionary<string, HistoryAsset>? named,
        CurrencyEffects? effects)
    {
        var start = from ?? ledger.FirstDayOf(portfolioIds) ?? to;
        var selected = ledger.PortfolioIndexes(portfolioIds);
        var days = new List<DateOnly>();
        var totals = new List<decimal>();
        var series = new AllocationSeries();
        var withoutPrice = new HashSet<Guid>();

        if (ledger.FirstDay is { } firstBooked)
        {
            for (var day = firstBooked < start ? firstBooked : start; day <= to; day = day.AddDays(1))
            {
                var booked = ledger.BookDay(day);

                effects?.BookDay(booked, day >= start);

                if (day < start)
                    continue;

                decimal total = 0;

                foreach (var portfolio in selected)
                {
                    var valuation = ledger.Valuation(portfolio);

                    total += valuation.Value;

                    foreach (var asset in valuation.WithoutPrice)
                        withoutPrice.Add(ledger.AssetId(asset));
                }

                days.Add(day);
                totals.Add(total);
                series.Day = days.Count - 1;
                split(series);
            }
        }

        var (parts, other) = Parts(series.Complete(days.Count), disjoint, named);

        return new AllocationSet(start, to, ledger.FirstDayOf(portfolioIds), days, totals, parts, other, [.. withoutPrice]);
    }

    /// <summary>
    /// The parts with a value on any day, by the value of the last day, then the highest value, then the key; the parts
    /// past the limit summed day by day where they do not overlap.
    /// </summary>
    private static (List<AllocationPart> Parts, List<decimal>? Other) Parts(
        Dictionary<string, List<decimal>> series,
        bool disjoint,
        Dictionary<string, HistoryAsset>? named)
    {
        var ordered = series
            .Where(static pair => pair.Value.Exists(static value => value != 0))
            .OrderByDescending(static pair => pair.Value[^1])
            .ThenByDescending(static pair => pair.Value.Max())
            .ThenBy(static pair => pair.Key, StringComparer.Ordinal)
            .ToList();

        var parts = ordered
            .Select((pair, rank) => new AllocationPart(pair.Key, named?.GetValueOrDefault(pair.Key), pair.Value[^1], rank < SeriesLimit ? pair.Value : null))
            .ToList();

        if (!disjoint || ordered.Count <= SeriesLimit)
            return (parts, null);

        var other = new decimal[ordered[0].Value.Count];

        foreach (var (_, values) in ordered.Skip(SeriesLimit))
        {
            for (var i = 0; i < values.Count; i++)
                other[i] += values[i];
        }

        return (parts, [.. other]);
    }

    /// <summary>
    /// The value of each part on each day of the range so far.
    /// </summary>
    private sealed class AllocationSeries
    {
        private readonly Dictionary<string, List<decimal>> values = [with(StringComparer.Ordinal)];

        public int Day { get; set; }

        public void Add(string key, decimal value)
        {
            if (!this.values.TryGetValue(key, out var days))
            {
                if (value == 0)
                    return;

                days = [];
                this.values[key] = days;
            }

            while (days.Count <= this.Day)
                days.Add(0);

            days[this.Day] += value;
        }

        public Dictionary<string, List<decimal>> Complete(int dayCount)
        {
            foreach (var days in this.values.Values)
            {
                while (days.Count < dayCount)
                    days.Add(0);
            }

            return this.values;
        }
    }
}
