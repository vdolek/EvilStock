namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// One asset of a selection of portfolios, day by day.
/// </summary>
public static class AssetHistory
{
    /// <summary>
    /// The asset of <paramref name="key"/> in the selected portfolios from <paramref name="from"/> to
    /// <paramref name="to"/>; <paramref name="from"/> defaults to the selection's first transaction.
    /// </summary>
    public static AssetHistorySet Calculate(
        IReadOnlyList<HistoryAsset> assets,
        IReadOnlyList<HistoryPrice> prices,
        IReadOnlyList<HistoryTransaction> transactions,
        IReadOnlySet<Guid> portfolioIds,
        string key,
        DateOnly? from,
        DateOnly to)
    {
        var ledger = new InvestmentLedger(assets, prices, transactions, to);
        var days = new Days(ledger, portfolioIds, key);
        var holdings = AssetHoldings.Calculate(ledger, portfolioIds, from, to, days);
        var holding = holdings.Assets.FirstOrDefault(holding => string.Equals(holding.Key, key, StringComparison.Ordinal));

        return new AssetHistorySet(holding, holding is null ? [] : days.Rows, holding is null ? [] : days.Trades, days.SelectionValue());
    }

    /// <summary>
    /// Takes the state of the asset in the selected portfolios after each booked day.
    /// </summary>
    private sealed class Days(InvestmentLedger ledger, IReadOnlySet<Guid> portfolioIds, string key) : IBookedDays
    {
        private readonly List<int> portfolios = ledger.PortfolioIndexes(portfolioIds);

        private readonly List<int> assets = Enumerable.Range(0, ledger.AssetCount).Where(asset => string.Equals(AssetKey.Of(ledger.Asset(asset)), key, StringComparison.Ordinal)).ToList();

        private readonly HashSet<Guid> assetIds = Enumerable.Range(0, ledger.AssetCount).Where(asset => string.Equals(AssetKey.Of(ledger.Asset(asset)), key, StringComparison.Ordinal)).Select(ledger.AssetId).ToHashSet();

        private Totals start;

        public List<AssetDay> Rows { get; } = [];

        public List<AssetTrade> Trades { get; } = [];

        public void Starting()
        {
            this.start = this.Current();
        }

        public void Booked(DateOnly day, List<BookedTransaction> booked, IReadOnlyDictionary<(int Portfolio, int Asset), decimal>? carried)
        {
            var now = this.Current();
            var profit = now.Unrealized - this.start.Unrealized + now.Realized - this.start.Realized + now.Income - this.start.Income - this.Carried(carried);

            this.Rows.Add(new AssetDay(day, now.Price, now.Quantity, now.Quantity > 0 ? now.Cost / now.Quantity : null, now.Value, profit));

            // The trades are the buys and sales of the transaction list, so that a paired payment for coins is one too.
            foreach (var row in TransactionJournal.DayRows(ledger, booked, portfolioIds))
            {
                if (row is { Kind: JournalKind.Buy or JournalKind.Sell, AssetId: { } assetId, Quantity: { } quantity and not 0 }
                    && this.assetIds.Contains(assetId)
                    && portfolioIds.Contains(row.PortfolioId))
                {
                    var amount = Math.Abs(row.Amount);

                    this.Trades.Add(new AssetTrade(day, row.PortfolioId, row.Kind, Math.Abs(quantity), amount / Math.Abs(quantity), amount, row.Realized));
                }
            }
        }

        private decimal Carried(IReadOnlyDictionary<(int Portfolio, int Asset), decimal>? carried)
        {
            return carried is null ? 0 : this.portfolios.Sum(portfolio => this.assets.Sum(asset => carried.GetValueOrDefault((portfolio, asset))));
        }

        public decimal SelectionValue()
        {
            return this.portfolios.Sum(portfolio => ledger.Valuation(portfolio).Value);
        }

        /// <summary>
        /// The sums over the selected portfolios now; a value and an unrealized profit are missing where pieces are held
        /// without a price.
        /// </summary>
        private Totals Current()
        {
            var totals = new Totals(Price: null, 0, 0, Value: 0, Unrealized: 0, 0, 0);

            foreach (var portfolio in this.portfolios)
            {
                foreach (var asset in this.assets)
                {
                    var state = ledger.Holding(portfolio, asset);
                    var value = state.Quantity == 0 ? 0 : state.Quantity * state.Price;
                    var unrealized = ledger.Asset(asset).Kind == AssetKind.Currency ? 0 : value - state.Cost;

                    totals = new Totals(
                        totals.Price ?? state.Price,
                        totals.Quantity + state.Quantity,
                        totals.Cost + state.Cost,
                        totals.Value + value,
                        totals.Unrealized + unrealized,
                        totals.Realized + state.Realized,
                        totals.Income + state.Income);
                }
            }

            return totals;
        }
    }

    private readonly record struct Totals(decimal? Price, decimal Quantity, decimal Cost, decimal? Value, decimal? Unrealized, decimal Realized, decimal Income);
}
