namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The assets a selection of portfolios holds or held, with their cost and profits.
/// </summary>
public static class AssetHoldings
{
    /// <summary>
    /// Each asset a selected portfolio holds at the start or the end of the range, or moves or earns on within it, from
    /// <paramref name="from"/> to <paramref name="to"/>; <paramref name="from"/> defaults to the selection's first
    /// transaction.
    /// </summary>
    public static AssetHoldingSet Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        DateOnly? from,
        DateOnly to)
    {
        return Calculate(new InvestmentLedger(assets, prices, transactions, to), portfolioIds, from, to, days: null);
    }

    /// <summary>
    /// The holdings from a fresh ledger; <paramref name="days"/> sees the ledger before the first day of the range and
    /// after each day of it.
    /// </summary>
    internal static AssetHoldingSet Calculate(InvestmentLedger ledger, IReadOnlySet<Guid> portfolioIds, DateOnly? from, DateOnly to, IBookedDays? days)
    {
        var start = from ?? ledger.FirstDayOf(portfolioIds) ?? to;
        var selected = ledger
            .PortfolioIndexes(portfolioIds)
            .ToDictionary(ledger.PortfolioId);

        if (ledger.FirstDay is not { } firstBooked)
            return new AssetHoldingSet(start, to, []);

        var starts = new Dictionary<(int Portfolio, int Asset), HoldingState>();
        var touched = new HashSet<(int Portfolio, int Asset)>();

        for (var day = firstBooked < start ? firstBooked : start; day <= to; day = day.AddDays(1))
        {
            // The ledger holds the end of the day before.
            if (day == start)
            {
                starts = Snapshot(ledger, selected.Values);
                days?.Starting();
            }

            var booked = ledger.BookDay(day);

            if (day < start)
                continue;

            Touch(ledger, selected, booked, touched);
            days?.Booked(day, booked);
        }

        var holdings = new List<(HistoryAsset Asset, PortfolioHolding Holding)>();

        foreach (var portfolio in selected.Values)
        {
            foreach (var asset in ledger.Assets(portfolio))
            {
                var end = ledger.Holding(portfolio, asset);
                var begin = starts.GetValueOrDefault((portfolio, asset));

                if (end.Quantity == 0 && begin.Quantity == 0 && !touched.Contains((portfolio, asset)))
                    continue;

                holdings.Add((ledger.Asset(asset), Holding(ledger.PortfolioId(portfolio), ledger.Asset(asset), begin, end)));
            }
        }

        var joined = holdings
            .GroupBy(static holding => AssetKey.Of(holding.Asset), StringComparer.Ordinal)
            .Select(static group => Join(group.Key, [.. group]))
            .OrderBy(static holding => holding.Value is null)
            .ThenByDescending(static holding => holding.Value)
            .ThenBy(static holding => holding.Key, StringComparer.Ordinal)
            .ToList();

        return new AssetHoldingSet(start, to, joined);
    }

    /// <summary>
    /// Notes each selected portfolio and asset a booked transaction moves or earns on.
    /// </summary>
    private static void Touch(InvestmentLedger ledger, Dictionary<Guid, int> selected, List<BookedTransaction> booked, HashSet<(int Portfolio, int Asset)> touched)
    {
        foreach (var transaction in booked)
        {
            if (!selected.TryGetValue(transaction.Transaction.PortfolioId, out var portfolio))
                continue;

            foreach (var entry in transaction.Entries)
                touched.Add((portfolio, entry.Asset));

            if (transaction.Transaction.SubjectAssetId is { } subjectAssetId && ledger.IndexOf(subjectAssetId) is { } subject)
                touched.Add((portfolio, subject));
        }
    }

    private static Dictionary<(int Portfolio, int Asset), HoldingState> Snapshot(InvestmentLedger ledger, IEnumerable<int> portfolios)
    {
        var states = new Dictionary<(int Portfolio, int Asset), HoldingState>();

        foreach (var portfolio in portfolios)
        {
            foreach (var asset in ledger.Assets(portfolio))
                states[(portfolio, asset)] = ledger.Holding(portfolio, asset);
        }

        return states;
    }

    private static PortfolioHolding Holding(Guid portfolioId, HistoryAsset asset, HoldingState begin, HoldingState end)
    {
        var cash = asset.Kind == AssetKind.Currency;
        var value = Value(end);
        var unrealizedEnd = cash ? 0 : Unrealized(end);
        var unrealizedBegin = cash ? 0 : Unrealized(begin);
        var realized = end.Realized - begin.Realized;
        var income = end.Income - begin.Income;

        return new PortfolioHolding(
            portfolioId,
            asset.Id,
            end.Quantity,
            value,
            cash ? 0 : end.Cost,
            cash ? null : unrealizedEnd,
            realized,
            income,
            unrealizedEnd - unrealizedBegin + realized + income,
            unrealizedEnd + end.Realized + end.Income);
    }

    private static AssetHolding Join(string key, List<(HistoryAsset Asset, PortfolioHolding Holding)> holdings)
    {
        var portfolios = holdings.ConvertAll(static holding => holding.Holding);
        var asset = holdings.Select(static holding => holding.Asset).FirstOrDefault(static asset => asset.Name is not null) ?? holdings[0].Asset;
        var cash = asset.Kind == AssetKind.Currency;
        var quantity = portfolios.Sum(static holding => holding.Quantity);
        var value = Sum(portfolios, static holding => holding.Value);
        var cost = portfolios.Sum(static holding => holding.Cost);

        return new AssetHolding(
            key,
            asset,
            quantity,
            value is { } total && quantity != 0 ? total / quantity : null,
            value,
            cost,
            !cash && quantity > 0 ? cost / quantity : null,
            cash ? null : Sum(portfolios, static holding => holding.Unrealized),
            portfolios.Sum(static holding => holding.Realized),
            portfolios.Sum(static holding => holding.Income),
            Sum(portfolios, static holding => holding.Profit),
            Sum(portfolios, static holding => holding.TotalProfit),
            portfolios);
    }

    /// <summary>
    /// The sum, missing where any part is.
    /// </summary>
    private static decimal? Sum(List<PortfolioHolding> holdings, Func<PortfolioHolding, decimal?> part)
    {
        decimal total = 0;

        foreach (var holding in holdings)
        {
            if (part(holding) is not { } value)
                return null;

            total += value;
        }

        return total;
    }

    /// <summary>
    /// The value of the pieces; missing where pieces are held without a price.
    /// </summary>
    private static decimal? Value(HoldingState state)
    {
        if (state.Quantity == 0)
            return 0;

        return state.Price is { } price ? state.Quantity * price : null;
    }

    private static decimal? Unrealized(HoldingState state)
    {
        if (state.Quantity == 0)
            return 0;

        return Value(state) is { } value ? value - state.Cost : null;
    }
}
