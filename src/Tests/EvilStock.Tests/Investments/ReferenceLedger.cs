using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// Books a <see cref="RandomWorld"/> by the definitions of SDD-005, independently of the application's ledger.
/// </summary>
internal sealed class ReferenceLedger
{
    private static readonly TransactionKind[] Order =
    [
        TransactionKind.StockSplit,
        TransactionKind.Deposit,
        TransactionKind.Reward,
        TransactionKind.Interest,
        TransactionKind.Dividend,
        TransactionKind.Buy,
        TransactionKind.CurrencyExchange,
        TransactionKind.TransferOut,
        TransactionKind.Sell,
        TransactionKind.Fee,
        TransactionKind.Withdrawal,
    ];

    private readonly Dictionary<Guid, HistoryAsset> assets = RandomWorld.Assets.ToDictionary(static asset => asset.Id);

    private readonly Dictionary<Guid, decimal> closes = [];

    private readonly Dictionary<(Guid PortfolioId, Guid AssetId), decimal> quantities = [];

    private readonly Dictionary<(Guid PortfolioId, Guid AssetId), decimal> costs = [];

    private readonly SortedDictionary<DateOnly, ReferenceLedgerDay> days = [];

    public ReferenceLedger(RandomWorld world)
    {
        var prices = world.Prices.ToLookup(static price => price.Day);
        var transactions = world.Transactions.ToLookup(static transaction => transaction.Day);
        IReadOnlyDictionary<Guid, decimal> previousRates = new Dictionary<Guid, decimal>();

        for (var day = world.Prices.Min(static price => price.Day); day <= world.Last; day = day.AddDays(1))
        {
            foreach (var price in prices[day])
                this.closes[price.AssetId] = price.Close;

            var rates = this.Rates();
            var overnight = new Dictionary<(Guid, Guid), decimal>(this.quantities);
            var todays = transactions[day].ToList();
            var bookings = new List<ReferenceBooking>();

            foreach (var kind in Order)
            {
                foreach (var transaction in todays.Where(transaction => transaction.Kind == kind))
                    bookings.AddRange(this.Book(transaction, todays, rates, overnight));
            }

            this.days[day] = new ReferenceLedgerDay(
                rates,
                previousRates,
                new Dictionary<Guid, decimal>(this.closes),
                new Dictionary<(Guid, Guid), decimal>(this.quantities),
                new Dictionary<(Guid, Guid), decimal>(this.costs),
                overnight,
                bookings);
            previousRates = rates;
        }
    }

    public ReferenceLedgerDay this[DateOnly day] => this.days[day];

    public bool IsCash(Guid assetId)
    {
        return this.assets[assetId].Kind == AssetKind.Currency;
    }

    public HistoryAsset Asset(Guid assetId)
    {
        return this.assets[assetId];
    }

    private Dictionary<Guid, decimal> Rates()
    {
        var rates = new Dictionary<Guid, decimal>();

        foreach (var asset in this.assets.Values)
        {
            if (asset.QuoteAssetId is not { } quoteId)
                rates[asset.Id] = 1;
            else if (this.closes.TryGetValue(asset.Id, out var close))
                rates[asset.Id] = asset.Kind == AssetKind.Currency || this.assets[quoteId].QuoteAssetId is null ? close : close * this.closes[quoteId];
        }

        return rates;
    }

    /// <summary>
    /// The bookings of a transaction; a transfer out books its transfer in as well.
    /// </summary>
    private List<ReferenceBooking> Book(
        HistoryTransaction transaction,
        List<HistoryTransaction> todays,
        Dictionary<Guid, decimal> rates,
        Dictionary<(Guid, Guid), decimal> overnight)
    {
        var portfolioId = transaction.PortfolioId;
        var kind = transaction.Kind;

        if (kind == TransactionKind.TransferOut)
            return this.BookTransfer(transaction, todays.Single(other => other.TransferOutTransactionId == transaction.Id), rates);

        var cash = transaction.Entries.Where(entry => this.IsCash(entry.AssetId)).Sum(entry => entry.Quantity * rates[entry.AssetId]);
        var fee = transaction.Fee is { } amount ? amount * rates[transaction.Entries.First(entry => this.IsCash(entry.AssetId)).AssetId] : 0;

        foreach (var entry in transaction.Entries)
        {
            if (kind == TransactionKind.StockSplit)
                Add(overnight, (portfolioId, entry.AssetId), entry.Quantity);
            else if (kind == TransactionKind.Buy && !this.IsCash(entry.AssetId))
                Add(this.costs, (portfolioId, entry.AssetId), -cash);
            else if (kind == TransactionKind.Sell && !this.IsCash(entry.AssetId))
                this.TakeCost(portfolioId, entry.AssetId, -entry.Quantity);

            Add(this.quantities, (portfolioId, entry.AssetId), entry.Quantity);
        }

        var reward = kind == TransactionKind.Reward ? transaction.Entries.Sum(entry => entry.Quantity * rates.GetValueOrDefault(entry.AssetId)) : 0;

        return [new ReferenceBooking(portfolioId, OtherPortfolioId: null, kind, Math.Abs(cash), CostMoved: 0, Income(kind, cash, fee) + reward, [.. transaction.Entries.Select(static entry => entry.AssetId)])];
    }

    /// <summary>
    /// A payout, a fee and the difference of a currency exchange are income; of a trade only its fee.
    /// </summary>
    private static decimal Income(TransactionKind kind, decimal cash, decimal fee)
    {
        if (kind is TransactionKind.Interest or TransactionKind.Dividend or TransactionKind.Fee or TransactionKind.CurrencyExchange)
            return cash;

        return kind is TransactionKind.Buy or TransactionKind.Sell ? -fee : 0;
    }

    private List<ReferenceBooking> BookTransfer(HistoryTransaction transferOut, HistoryTransaction transferIn, Dictionary<Guid, decimal> rates)
    {
        var (assetId, moved) = (transferOut.Entries[0].AssetId, -transferOut.Entries[0].Quantity);
        var market = moved * rates[assetId];
        var cost = this.IsCash(assetId) ? market : this.TakeCost(transferOut.PortfolioId, assetId, moved);

        if (!this.IsCash(assetId))
            Add(this.costs, (transferIn.PortfolioId, assetId), cost);

        Add(this.quantities, (transferOut.PortfolioId, assetId), -moved);
        Add(this.quantities, (transferIn.PortfolioId, assetId), moved);

        return
        [
            new ReferenceBooking(transferOut.PortfolioId, transferIn.PortfolioId, TransactionKind.TransferOut, market, cost, Income: 0, [assetId]),
            new ReferenceBooking(transferIn.PortfolioId, transferOut.PortfolioId, TransactionKind.TransferIn, market, cost, Income: 0, [assetId]),
        ];
    }

    private decimal TakeCost(Guid portfolioId, Guid assetId, decimal pieces)
    {
        var held = this.quantities.GetValueOrDefault((portfolioId, assetId));
        var cost = this.costs.GetValueOrDefault((portfolioId, assetId));
        var share = held > pieces ? cost * pieces / held : cost;

        this.costs[(portfolioId, assetId)] = cost - share;

        return share;
    }

    private static void Add(Dictionary<(Guid, Guid), decimal> amounts, (Guid, Guid) key, decimal amount)
    {
        amounts[key] = amounts.GetValueOrDefault(key) + amount;
    }
}
