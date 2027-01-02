using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// Quantities and costs of every portfolio, booked day by day; answers each booked transaction and what a portfolio
/// holds. Every portfolio is booked, so a transfer across a selection's boundary carries its cost from the other side.
/// </summary>
internal sealed class InvestmentLedger
{
    // An unpaired transfer in of coins worth less than this on its day is dust: no deposit and no cost.
    private const decimal DustValue = 1;

    private readonly IReadOnlyList<HistoryAsset> assets;

    private readonly Dictionary<Guid, int> assetIndex;

    private readonly bool[] cash;

    private readonly bool[] crypto;

    private readonly int[] quote;

    private readonly HistoryPrice[][] priceRows;

    private readonly int[] pricePointers;

    private readonly decimal?[] closes;

    private readonly decimal?[] czkPrices;

    private readonly List<HistoryTransaction> transactions;

    private readonly Guid[] portfolioIds;

    private readonly Dictionary<Guid, int> portfolioIndex;

    private readonly Dictionary<Guid, Guid> transferOutPortfolios;

    private readonly Dictionary<Guid, HistoryTransaction> transferIns;

    // The cost each paired transfer out took away, by asset, for its transfer in to bring.
    private readonly Dictionary<Guid, Dictionary<int, decimal>> transferredCosts = [];

    private readonly decimal[][] quantities;

    private readonly decimal[][] costs;

    // The profit realized and the income received by each portfolio on each asset since the first transaction.
    private readonly decimal[][] realized;

    private readonly decimal[][] income;

    // The assets each portfolio books, in asset order.
    private readonly int[][] portfolioAssets;

    // At the end of the day each portfolio was last valued, the value of the assets it held with a price and the
    // assets it held without one, in asset order.
    private readonly decimal[] values;

    private readonly List<int>[] unpriced;

    private readonly int[] valuedDays;

    private int bookedDays;

    private int next;

    public InvestmentLedger(IReadOnlyList<HistoryAsset> assets, IReadOnlyList<HistoryPrice> prices, IReadOnlyList<HistoryTransaction> transactions, DateOnly to)
    {
        this.assets = assets;

        var indexOfAsset = assets
            .Select(static (asset, index) => (asset.Id, index))
            .ToDictionary(static pair => pair.Id, static pair => pair.index);

        this.assetIndex = indexOfAsset;
        this.cash = assets.Select(static asset => asset.Kind == AssetKind.Currency).ToArray();
        this.crypto = assets.Select(static asset => asset.Kind == AssetKind.Crypto).ToArray();
        this.quote = assets.Select(asset => asset.QuoteAssetId is { } quoteAssetId ? indexOfAsset[quoteAssetId] : -1).ToArray();

        var trimmed = Trimmed(transactions);

        this.priceRows = PriceRows(prices, trimmed, assets, indexOfAsset, to);
        this.pricePointers = new int[assets.Count];
        this.closes = new decimal?[assets.Count];
        this.czkPrices = new decimal?[assets.Count];

        this.transactions = Booked(trimmed, to);

        this.portfolioIds = this.transactions
            .Select(static transaction => transaction.PortfolioId)
            .Distinct()
            .ToArray();

        this.portfolioIndex = this.portfolioIds
            .Select(static (portfolioId, index) => (portfolioId, index))
            .ToDictionary(static pair => pair.portfolioId, static pair => pair.index);

        this.transferOutPortfolios = this.transactions
            .Where(static transaction => transaction.Kind == TransactionKind.TransferOut)
            .ToDictionary(static transaction => transaction.Id, static transaction => transaction.PortfolioId);

        var outPortfolios = this.transferOutPortfolios;

        this.transferIns = this.transactions
            .Where(transaction => transaction.Kind == TransactionKind.TransferIn
                && transaction.TransferOutTransactionId is { } transferOutTransactionId
                && outPortfolios.ContainsKey(transferOutTransactionId))
            .ToDictionary(static transaction => transaction.TransferOutTransactionId!.Value);

        this.quantities = this.portfolioIndex.Select(_ => new decimal[assets.Count]).ToArray();
        this.costs = this.portfolioIndex.Select(_ => new decimal[assets.Count]).ToArray();
        this.realized = this.portfolioIndex.Select(_ => new decimal[assets.Count]).ToArray();
        this.income = this.portfolioIndex.Select(_ => new decimal[assets.Count]).ToArray();
        this.portfolioAssets = this.PortfolioAssets();
        this.values = new decimal[this.portfolioIndex.Count];
        this.unpriced = this.portfolioIndex.Select(static _ => new List<int>()).ToArray();
        this.valuedDays = new int[this.portfolioIndex.Count];
    }

    public DateOnly? FirstDay => this.transactions.Count > 0 ? this.transactions[0].Day : null;

    public DateOnly? FirstDayOf(IReadOnlySet<Guid> portfolioIds)
    {
        return this.transactions.Find(transaction => portfolioIds.Contains(transaction.PortfolioId))?.Day;
    }

    /// <summary>
    /// The indexes of the booked portfolios among <paramref name="portfolioIds"/>, in booked order.
    /// </summary>
    public List<int> PortfolioIndexes(IReadOnlySet<Guid> portfolioIds)
    {
        return this.portfolioIndex
            .Where(pair => portfolioIds.Contains(pair.Key))
            .Select(static pair => pair.Value)
            .ToList();
    }

    /// <summary>
    /// What the portfolio holds at the end of the last booked day, valued at its prices once a day.
    /// </summary>
    public PortfolioValuation Valuation(int portfolio)
    {
        var assetsWithoutPrice = this.unpriced[portfolio];

        if (this.valuedDays[portfolio] == this.bookedDays)
            return new PortfolioValuation(this.values[portfolio], assetsWithoutPrice);

        var quantity = this.quantities[portfolio];
        decimal value = 0;

        assetsWithoutPrice.Clear();

        foreach (var asset in this.portfolioAssets[portfolio])
        {
            if (quantity[asset] == 0)
                continue;

            if (this.czkPrices[asset] is { } czkPrice)
                value += quantity[asset] * czkPrice;
            else
                assetsWithoutPrice.Add(asset);
        }

        this.values[portfolio] = value;
        this.valuedDays[portfolio] = this.bookedDays;

        return new PortfolioValuation(value, assetsWithoutPrice);
    }

    public Guid AssetId(int asset)
    {
        return this.assets[asset].Id;
    }

    public int AssetCount => this.assets.Count;

    public int? IndexOf(Guid assetId)
    {
        return this.assetIndex.TryGetValue(assetId, out var asset) ? asset : null;
    }

    public HistoryAsset Asset(int asset)
    {
        return this.assets[asset];
    }

    public Guid PortfolioId(int portfolio)
    {
        return this.portfolioIds[portfolio];
    }

    /// <summary>
    /// The assets the portfolio's transactions move or earn on, in asset order.
    /// </summary>
    public IReadOnlyList<int> Assets(int portfolio)
    {
        return this.portfolioAssets[portfolio];
    }

    /// <summary>
    /// What the portfolio holds of the asset at the end of the last booked day; a cost, a realized profit or an income
    /// of cash is zero.
    /// </summary>
    public HoldingState Holding(int portfolio, int asset)
    {
        return new HoldingState(
            this.quantities[portfolio][asset],
            this.costs[portfolio][asset],
            this.czkPrices[asset],
            this.realized[portfolio][asset],
            this.income[portfolio][asset]);
    }

    /// <summary>
    /// The value of one piece of the asset in CZK at the last booked day; none without a price.
    /// </summary>
    public decimal? CzkPrice(int asset)
    {
        return this.czkPrices[asset];
    }

    /// <summary>
    /// The last known close of the asset in its quote asset.
    /// </summary>
    public decimal? Close(int asset)
    {
        return this.closes[asset];
    }

    /// <summary>
    /// Books the day's transactions after its prices; answers each transaction as booked, in booked order.
    /// </summary>
    public List<BookedTransaction> BookDay(DateOnly day)
    {
        this.UpdatePrices(day);

        var start = this.next;

        while (this.next < this.transactions.Count && this.transactions[this.next].Day == day)
            this.next++;

        // The state is taken at the end of the day, so the kind sets the order, never the source: what adds or is
        // neutral first, a transfer in without its other side among them, then the exchanges, then the transfers, each
        // out followed by its in, and what takes away last.
        var dayTransactions = this.transactions[start..this.next];
        var transferOuts = dayTransactions.FindAll(static transaction => transaction.Kind == TransactionKind.TransferOut);
        var ordered = new List<HistoryTransaction>(dayTransactions.Count);

        ordered.AddRange(dayTransactions.Where(transaction => transaction.Kind is not (TransactionKind.Exchange or TransactionKind.TransferOut or TransactionKind.TransferIn
            or TransactionKind.Sell or TransactionKind.Withdrawal or TransactionKind.Fee)
            || (transaction.Kind == TransactionKind.TransferIn && this.PairedTransferOutId(transaction) is null)));
        ordered.AddRange(dayTransactions.Where(static transaction => transaction.Kind == TransactionKind.Exchange));

        // A portfolio passes on what it receives the same day only after receiving it.
        while (transferOuts.Count > 0)
        {
            var transferOut = transferOuts.Find(candidate => !transferOuts.Exists(other => this.transferIns.GetValueOrDefault(other.Id)?.PortfolioId == candidate.PortfolioId && other != candidate))
                ?? transferOuts[0];

            transferOuts.Remove(transferOut);
            ordered.Add(transferOut);

            if (this.transferIns.TryGetValue(transferOut.Id, out var transferIn))
                ordered.Add(transferIn);
        }

        ordered.AddRange(dayTransactions.Where(static transaction => transaction.Kind is TransactionKind.Sell or TransactionKind.Withdrawal or TransactionKind.Fee));

        this.bookedDays++;

        return ordered.ConvertAll(this.Book);
    }

    private BookedTransaction Book(HistoryTransaction transaction)
    {
        if (transaction.Kind == TransactionKind.StockSplit)
        {
            var split = transaction.Corporate is { } corporate ? this.Reorganize(transaction, corporate) : this.Split(transaction);

            return new BookedTransaction(transaction, Market: 0, CostMoved: 0, Dust: false, OtherPortfolioId: null, Priced: true, split);
        }

        var pairedTransferOutId = this.PairedTransferOutId(transaction);

        var dust = transaction.Kind == TransactionKind.TransferIn && pairedTransferOutId is null && this.Dust(transaction);
        var (market, costMoved, entries) = this.BookEntries(transaction, pairedTransferOutId, dust);

        this.BookIncome(transaction);

        var otherPortfolioId = transaction.Kind switch
        {
            TransactionKind.TransferOut => this.transferIns.GetValueOrDefault(transaction.Id)?.PortfolioId,
            TransactionKind.TransferIn => pairedTransferOutId is { } transferOutId ? this.transferOutPortfolios[transferOutId] : null,
            TransactionKind.Deposit or TransactionKind.Withdrawal or TransactionKind.Buy or TransactionKind.Sell or TransactionKind.CurrencyExchange
                or TransactionKind.Dividend or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.Interest
                or TransactionKind.StockSplit or TransactionKind.Reward or TransactionKind.StakingReward or TransactionKind.Exchange
                or TransactionKind.Vesting => null,
            _ => throw new UnreachableException(),
        };

        var transfer = transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn;

        return new BookedTransaction(transaction, market, costMoved, dust, otherPortfolioId, !transfer || this.Priced(transaction), entries);
    }

    private Guid? PairedTransferOutId(HistoryTransaction transaction)
    {
        return transaction.Kind == TransactionKind.TransferIn
            && transaction.TransferOutTransactionId is { } transferOutTransactionId
            && this.transferOutPortfolios.ContainsKey(transferOutTransactionId)
                ? transferOutTransactionId
                : null;
    }

    /// <summary>
    /// Moves the quantities; a split moves no value and keeps the cost.
    /// </summary>
    private List<BookedEntry> Split(HistoryTransaction transaction)
    {
        var quantity = this.quantities[this.portfolioIndex[transaction.PortfolioId]];
        var entries = new List<BookedEntry>(transaction.Entries.Count);

        foreach (var entry in transaction.Entries)
        {
            var asset = this.assetIndex[entry.AssetId];

            quantity[asset] += entry.Quantity;
            entries.Add(new BookedEntry(asset, entry.Quantity, Market: 0, Cost: 0, Realized: 0));
        }

        return entries;
    }

    /// <summary>
    /// A spin-off or a merger moves cost from the old asset to the new one and realizes nothing; its cash moves as it
    /// is.
    /// </summary>
    private List<BookedEntry> Reorganize(HistoryTransaction transaction, CorporateAction corporate)
    {
        var portfolio = this.portfolioIndex[transaction.PortfolioId];
        var quantity = this.quantities[portfolio];
        var from = this.assetIndex[corporate.FromAssetId];
        var to = this.assetIndex[corporate.ToAssetId];
        var entries = new List<BookedEntry>(transaction.Entries.Count);
        var moved = transaction.Entries.Any(entry => entry.AssetId == corporate.ToAssetId)
            ? this.MovedCost(transaction, corporate, portfolio, from)
            : 0;

        this.costs[portfolio][from] -= moved;
        this.costs[portfolio][to] += moved;

        foreach (var entry in transaction.Entries)
        {
            var asset = this.assetIndex[entry.AssetId];
            var cost = 0m;

            if (asset == to)
                cost = moved;
            else if (asset == from)
                cost = -moved;

            quantity[asset] += entry.Quantity;
            entries.Add(new BookedEntry(asset, entry.Quantity, Math.Abs(entry.Quantity) * (this.czkPrices[asset] ?? 0), cost, Realized: 0));
        }

        return entries;
    }

    private decimal MovedCost(HistoryTransaction transaction, CorporateAction corporate, int portfolio, int from)
    {
        if (corporate.Kind == CorporateEventKind.SpinOff)
            return this.costs[portfolio][from] * corporate.CostShare;

        var removed = -transaction.Entries.Where(entry => entry.AssetId == corporate.FromAssetId).Sum(static entry => entry.Quantity);

        return AverageCost.Share(this.costs[portfolio][from], this.quantities[portfolio][from], removed);
    }

    /// <summary>
    /// A dividend or a return of capital is income of the asset it comes from, interest of its currency, in the value of
    /// the day of the cash.
    /// </summary>
    private void BookIncome(HistoryTransaction transaction)
    {
        var earned = this.income[this.portfolioIndex[transaction.PortfolioId]];

        if (transaction.Kind is TransactionKind.Dividend or TransactionKind.CapitalReturn)
        {
            if (transaction.SubjectAssetId is { } subjectAssetId && this.assetIndex.TryGetValue(subjectAssetId, out var subject))
                earned[subject] += this.CashValue(transaction);
        }
        else if (transaction.Kind == TransactionKind.Interest)
        {
            foreach (var entry in transaction.Entries.Where(entry => this.cash[this.assetIndex[entry.AssetId]]))
                earned[this.assetIndex[entry.AssetId]] += entry.Quantity * (this.czkPrices[this.assetIndex[entry.AssetId]] ?? 0);
        }
    }

    /// <summary>
    /// The signed value of the day of the transaction's cash.
    /// </summary>
    private decimal CashValue(HistoryTransaction transaction)
    {
        return transaction.Entries
            .Where(entry => this.cash[this.assetIndex[entry.AssetId]])
            .Sum(entry => entry.Quantity * (this.czkPrices[this.assetIndex[entry.AssetId]] ?? 0));
    }

    private bool Priced(HistoryTransaction transaction)
    {
        return transaction.Entries.All(entry => this.czkPrices[this.assetIndex[entry.AssetId]] is not null);
    }

    /// <summary>
    /// Whether every entry is a coin and all of them are worth less than <see cref="DustValue"/> on the day; a coin
    /// without a price is worth nothing.
    /// </summary>
    private bool Dust(HistoryTransaction transaction)
    {
        return transaction.Entries.All(entry => this.crypto[this.assetIndex[entry.AssetId]])
            && transaction.Entries.Sum(entry => Math.Abs(entry.Quantity) * (this.czkPrices[this.assetIndex[entry.AssetId]] ?? 0)) < DustValue;
    }

    /// <summary>
    /// Moves the quantities and costs; answers the value of the day of every entry and the cost that came or went with
    /// them. What an exchange gives away passes its cost to what it receives; so does a paired transfer out to the
    /// assets its transfer in receives and it did not give. Dust adds no cost.
    /// </summary>
    private BookedEntries BookEntries(HistoryTransaction transaction, Guid? pairedTransferOutId, bool dust)
    {
        var portfolio = this.portfolioIndex[transaction.PortfolioId];
        var quantity = this.quantities[portfolio];

        var transferred = pairedTransferOutId is { } transferOutId ? this.transferredCosts.GetValueOrDefault(transferOutId) : null;
        var brought = transferred is null ? null : this.Brought(transaction, transferred);
        var paired = transaction.Kind == TransactionKind.TransferOut && this.transferIns.ContainsKey(transaction.Id);
        var taken = paired ? new Dictionary<int, decimal>() : null;

        decimal costGiven = 0;

        var realizes = Realizes(transaction.Kind, paired);
        var proceeds = this.SaleProceeds(transaction);
        var entries = new List<BookedEntry>(transaction.Entries.Count);

        // What goes away first, so an exchange knows the cost it gave.
        foreach (var entry in transaction.Entries.OrderBy(static entry => entry.Quantity))
        {
            var asset = this.assetIndex[entry.AssetId];
            var entryMarket = Math.Abs(entry.Quantity) * (this.czkPrices[asset] ?? 0);
            decimal entryCost = 0;
            decimal entryRealized = 0;

            if (this.cash[asset])
            {
                // Cash carries no cost; it moves at its value of the day.
                costGiven += entry.Quantity < 0 ? entryMarket : 0;

                if (entry.Quantity < 0)
                    taken?[asset] = taken.GetValueOrDefault(asset) + entryMarket;
            }
            else if (entry.Quantity < 0)
            {
                (var share, entryRealized) = this.Take(portfolio, asset, -entry.Quantity, realizes ? proceeds ?? entryMarket : null);

                costGiven += share;
                entryCost = -share;
                taken?[asset] = taken.GetValueOrDefault(asset) + share;
            }
            else if (entry.Quantity > 0)
            {
                var added = this.AddedCost(transaction, entryMarket, costGiven, brought?.GetValueOrDefault(asset, entryMarket) ?? (dust ? 0 : entryMarket));

                this.costs[portfolio][asset] += added;
                entryCost = added;
            }

            quantity[asset] += entry.Quantity;
            entries.Add(new BookedEntry(asset, entry.Quantity, entryMarket, entryCost, entryRealized));
        }

        if (taken is not null)
            this.transferredCosts[transaction.Id] = taken;

        return new BookedEntries(
            entries.Sum(static entry => entry.Market),
            entries.Sum(entry => this.cash[entry.Asset] ? entry.Market : Math.Abs(entry.Cost)),
            entries);
    }

    /// <summary>
    /// What leaves the records realizes its profit; a paired transfer out does not.
    /// </summary>
    private static bool Realizes(TransactionKind kind, bool paired)
    {
        return kind is TransactionKind.Sell or TransactionKind.Withdrawal or TransactionKind.Fee
            || (kind == TransactionKind.TransferOut && !paired);
    }

    /// <summary>
    /// Takes the cost the pieces carry; where they leave the records at <paramref name="realizedAt"/>, realizes the
    /// difference.
    /// </summary>
    private TakenCost Take(int portfolio, int asset, decimal pieces, decimal? realizedAt)
    {
        var share = AverageCost.Share(this.costs[portfolio][asset], this.quantities[portfolio][asset], pieces);

        this.costs[portfolio][asset] -= share;

        if (realizedAt is not { } at)
            return new TakenCost(share, 0);

        this.realized[portfolio][asset] += at - share;

        return new TakenCost(share, at - share);
    }

    /// <summary>
    /// What a sale of one asset received, at its value of the day; none for another transaction, which realizes at the
    /// value of the day of what it gives.
    /// </summary>
    private decimal? SaleProceeds(HistoryTransaction transaction)
    {
        if (transaction.Kind != TransactionKind.Sell || transaction.Entries.Where(entry => entry.Quantity < 0 && !this.cash[this.assetIndex[entry.AssetId]]).Take(2).Count() != 1)
            return null;

        return transaction.Entries
            .Where(entry => entry.Quantity > 0 && this.cash[this.assetIndex[entry.AssetId]])
            .Sum(entry => entry.Quantity * (this.czkPrices[this.assetIndex[entry.AssetId]] ?? 0));
    }

    /// <summary>
    /// The cost a paired transfer out took, by asset, for its transfer in to bring. What it took of assets the transfer
    /// in does not receive goes to the received assets it did not give, by their value of the day, or evenly where none
    /// has a price.
    /// </summary>
    private Dictionary<int, decimal> Brought(HistoryTransaction transferIn, Dictionary<int, decimal> transferred)
    {
        var received = transferIn.Entries
            .Where(static entry => entry.Quantity > 0)
            .Select(entry => this.assetIndex[entry.AssetId])
            .Distinct()
            .ToList();
        var given = transferred
            .Where(pair => !received.Contains(pair.Key))
            .Sum(static pair => pair.Value);
        var taking = received.FindAll(asset => !transferred.ContainsKey(asset));

        if (taking.Count == 0)
            return transferred;

        var markets = taking.ToDictionary(
            static asset => asset,
            asset => transferIn.Entries
                .Where(entry => this.assetIndex[entry.AssetId] == asset)
                .Sum(entry => entry.Quantity * (this.czkPrices[asset] ?? 0)));
        var total = markets.Values.Sum();

        var brought = new Dictionary<int, decimal>(transferred);

        foreach (var (asset, assetMarket) in markets)
            brought[asset] = total > 0 ? given * assetMarket / total : given / taking.Count;

        return brought;
    }

    /// <summary>
    /// The cost an entry adds: a buy and an exchange receive one asset, which takes the whole payment or the cost given;
    /// a transfer in brings the cost its pair took away; a dividend in kind and a reward cost nothing.
    /// </summary>
    private decimal AddedCost(HistoryTransaction transaction, decimal market, decimal given, decimal transferred)
    {
        return transaction.Kind switch
        {
            TransactionKind.Buy => this.Paid(transaction),
            TransactionKind.Exchange => given,
            TransactionKind.Deposit or TransactionKind.Vesting => market,
            TransactionKind.TransferIn => transferred,
            TransactionKind.Withdrawal or TransactionKind.Sell or TransactionKind.CurrencyExchange or TransactionKind.Dividend or TransactionKind.Interest
                or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.TransferOut or TransactionKind.StockSplit
                or TransactionKind.Reward or TransactionKind.StakingReward => 0,
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The value of the day of the cash a transaction gives away.
    /// </summary>
    private decimal Paid(HistoryTransaction transaction)
    {
        return transaction.Entries
            .Where(entry => this.cash[this.assetIndex[entry.AssetId]] && entry.Quantity < 0)
            .Sum(entry => -entry.Quantity * (this.czkPrices[this.assetIndex[entry.AssetId]] ?? 0));
    }

    /// <summary>
    /// The prices of each asset up to <paramref name="to"/> by day: the source's, and on a day the source has none for
    /// an asset, the price of its trades that day.
    /// </summary>
    private static HistoryPrice[][] PriceRows(IReadOnlyList<HistoryPrice> prices, IReadOnlyList<HistoryTransaction> transactions, IReadOnlyList<HistoryAsset> assets, Dictionary<Guid, int> indexOfAsset, DateOnly to)
    {
        var rows = new List<HistoryPrice>[assets.Count];

        for (var asset = 0; asset < rows.Length; asset++)
            rows[asset] = [];

        foreach (var price in prices)
            rows[indexOfAsset[price.AssetId]].Add(price);

        for (var asset = 0; asset < rows.Length; asset++)
            rows[asset] = ByDay(rows[asset]);

        var traded = new HashSet<int>();

        foreach (var trade in TradePrices(rows, transactions, assets, indexOfAsset))
        {
            var asset = indexOfAsset[trade.AssetId];

            rows[asset].Add(trade);
            traded.Add(asset);
        }

        foreach (var asset in traded)
            rows[asset] = ByDay(rows[asset]);

        return rows.Select(assetRows => assetRows
            .Where(price => price.Day <= to)
            .ToArray())
            .ToArray();
    }

    /// <summary>
    /// The prices by day, in their given order within a day.
    /// </summary>
    private static List<HistoryPrice> ByDay(List<HistoryPrice> rows)
    {
        for (var row = 1; row < rows.Count; row++)
        {
            if (rows[row].Day < rows[row - 1].Day)
                return rows.OrderBy(static price => price.Day).ToList();
        }

        return rows;
    }

    /// <summary>
    /// On a day the source has no price for an asset, the price of its trades that day: the cash paid or received in
    /// the asset's quote currency per piece, over all of them.
    /// </summary>
    private static List<HistoryPrice> TradePrices(List<HistoryPrice>[] sourceRows, IReadOnlyList<HistoryTransaction> transactions, IReadOnlyList<HistoryAsset> assets, Dictionary<Guid, int> indexOfAsset)
    {
        var trades = new Dictionary<(Guid AssetId, DateOnly Day), (decimal Cash, decimal Pieces)>();

        foreach (var transaction in transactions.Where(static transaction => transaction.Kind is TransactionKind.Buy or TransactionKind.Sell))
        {
            if (transaction.Entries is not [var first, var second])
                continue;

            var (piece, cash) = assets[indexOfAsset[first.AssetId]].Kind == AssetKind.Currency ? (second, first) : (first, second);
            var pieceIndex = indexOfAsset[piece.AssetId];
            var asset = assets[pieceIndex];
            var priced = asset.Kind != AssetKind.Currency && asset.QuoteAssetId == cash.AssetId && piece.Quantity != 0 && cash.Quantity != 0;
            var key = (piece.AssetId, transaction.Day);

            if (!priced || HasDay(sourceRows[pieceIndex], transaction.Day))
                continue;

            var (paid, pieces) = trades.GetValueOrDefault(key);
            trades[key] = (paid + Math.Abs(cash.Quantity), pieces + Math.Abs(piece.Quantity));
        }

        return trades.Select(static trade => new HistoryPrice(trade.Key.AssetId, trade.Key.Day, trade.Value.Cash / trade.Value.Pieces)).ToList();
    }

    /// <summary>
    /// Whether the prices, by day, have one on <paramref name="day"/>.
    /// </summary>
    private static bool HasDay(List<HistoryPrice> rows, DateOnly day)
    {
        var (low, high) = (0, rows.Count - 1);

        while (low <= high)
        {
            var middle = low + ((high - low) / 2);

            if (rows[middle].Day == day)
                return true;

            if (rows[middle].Day < day)
                low = middle + 1;
            else
                high = middle - 1;
        }

        return false;
    }

    /// <summary>
    /// The transactions with every quantity without trailing zeros.
    /// </summary>
    private static List<HistoryTransaction> Trimmed(IReadOnlyList<HistoryTransaction> transactions)
    {
        return transactions.Select(static transaction => transaction with { Entries = transaction.Entries.Select(static entry => entry with { Quantity = Trimmed(entry.Quantity) }).ToArray() }).ToList();
    }

    /// <summary>
    /// The number without trailing zeros: a quotient takes the smallest scale that holds it.
    /// </summary>
    private static decimal Trimmed(decimal value)
    {
        return value / 1.0000000000000000000000000000m;
    }

    /// <summary>
    /// The transactions up to <paramref name="to"/> by day. Both sides of a transfer pair are booked on the earlier
    /// one's day, so nothing is in transit, also where the later one lies after <paramref name="to"/>.
    /// </summary>
    private static List<HistoryTransaction> Booked(IReadOnlyList<HistoryTransaction> transactions, DateOnly to)
    {
        var transferOutDays = transactions
            .Where(static transaction => transaction.Kind == TransactionKind.TransferOut)
            .ToDictionary(static transaction => transaction.Id, static transaction => transaction.Day);
        var pairDays = transactions
            .Where(transaction => transaction.Kind == TransactionKind.TransferIn
                && transaction.TransferOutTransactionId is { } transferOutTransactionId
                && transferOutDays.ContainsKey(transferOutTransactionId))
            .ToDictionary(
                static transaction => transaction.TransferOutTransactionId!.Value,
                transaction => DateOnly.FromDayNumber(Math.Min(transaction.Day.DayNumber, transferOutDays[transaction.TransferOutTransactionId!.Value].DayNumber)));

        return transactions
            .Select(transaction => pairDays.TryGetValue(transaction.TransferOutTransactionId ?? transaction.Id, out var pairDay) ? transaction with { Day = pairDay } : transaction)
            .Where(transaction => transaction.Day <= to)
            .OrderBy(static transaction => transaction.Day)
            .ToList();
    }

    /// <summary>
    /// The assets each portfolio's booked transactions move or earn on, in asset order.
    /// </summary>
    private int[][] PortfolioAssets()
    {
        var booked = this.portfolioIndex.Select(static _ => new SortedSet<int>()).ToArray();

        foreach (var transaction in this.transactions)
        {
            var portfolio = booked[this.portfolioIndex[transaction.PortfolioId]];

            foreach (var entry in transaction.Entries)
                portfolio.Add(this.assetIndex[entry.AssetId]);

            if (transaction.SubjectAssetId is { } subjectAssetId && this.assetIndex.TryGetValue(subjectAssetId, out var subject))
                portfolio.Add(subject);
        }

        return booked.Select(static assets => assets.ToArray()).ToArray();
    }

    /// <summary>
    /// A day without a price has the last known one. Only a currency without a quote, the koruna, is worth one.
    /// </summary>
    private void UpdatePrices(DateOnly day)
    {
        for (var asset = 0; asset < this.assets.Count; asset++)
        {
            var rows = this.priceRows[asset];

            for (; this.pricePointers[asset] < rows.Length && rows[this.pricePointers[asset]].Day <= day; this.pricePointers[asset]++)
                this.closes[asset] = Trimmed(rows[this.pricePointers[asset]].Close);
        }

        for (var asset = 0; asset < this.assets.Count; asset++)
        {
            decimal? czkPrice = this.cash[asset] || this.quote[asset] >= 0 ? 1 : null;

            // A fund, its currency, the koruna; a longer chain is a cycle and has no price.
            var depth = 0;

            for (var current = asset; this.quote[current] >= 0 && czkPrice is not null; current = this.quote[current])
                czkPrice = ++depth > 2 ? null : czkPrice * this.closes[current];

            this.czkPrices[asset] = czkPrice;
        }
    }

    /// <summary>
    /// The cost taken pieces carried and the profit they realized.
    /// </summary>
    private readonly record struct TakenCost(decimal Share, decimal Realized);

    /// <summary>
    /// The market value of the entries in CZK, the cost a transfer carried with them, and each entry as booked.
    /// </summary>
    private readonly record struct BookedEntries(decimal Market, decimal CostMoved, List<BookedEntry> Entries);
}
