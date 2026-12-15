using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// Quantities and costs of every portfolio, booked day by day, and the totals of the selection. Every portfolio is
/// booked, so a transfer across the selection's boundary carries its cost from the other side.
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

    private readonly IReadOnlySet<Guid> portfolioIds;

    private readonly Dictionary<Guid, int> portfolioIndex;

    private readonly Dictionary<Guid, Guid> transferOutPortfolios;

    private readonly Dictionary<Guid, HistoryTransaction> transferIns;

    // The cost each paired transfer out took away, by asset, for its transfer in to bring.
    private readonly Dictionary<Guid, Dictionary<int, decimal>> transferredCosts = [];

    private readonly decimal[][] quantities;

    private readonly decimal[][] costs;

    private readonly SortedSet<int> withoutPrice = [];

    private int next;

    public InvestmentLedger(IReadOnlyList<HistoryAsset> assets, IReadOnlyList<HistoryPrice> prices, IReadOnlyList<HistoryTransaction> transactions, IReadOnlySet<Guid> portfolioIds, DateOnly to)
    {
        this.assets = assets;
        this.portfolioIds = portfolioIds;

        var indexOfAsset = assets
            .Select(static (asset, index) => (asset.Id, index))
            .ToDictionary(static pair => pair.Id, static pair => pair.index);

        this.assetIndex = indexOfAsset;
        this.cash = [.. assets.Select(static asset => asset.Kind == AssetKind.Currency)];
        this.crypto = [.. assets.Select(static asset => asset.Kind == AssetKind.Crypto)];
        this.quote = [.. assets.Select(asset => asset.QuoteAssetId is { } quoteAssetId ? indexOfAsset[quoteAssetId] : -1)];

        var priceLookup = WithTradePrices(prices, transactions, assets, indexOfAsset)
            .Where(price => price.Day <= to)
            .ToLookup(price => indexOfAsset[price.AssetId]);

        this.priceRows =
        [
            .. assets.Select((_, asset) => priceLookup[asset]
                .OrderBy(static price => price.Day)
                .ToArray()),
        ];
        this.pricePointers = new int[assets.Count];
        this.closes = new decimal?[assets.Count];
        this.czkPrices = new decimal?[assets.Count];

        this.transactions = Booked(transactions, to);

        this.portfolioIndex = this.transactions
            .Select(static transaction => transaction.PortfolioId)
            .Distinct()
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

        this.quantities = [.. this.portfolioIndex.Select(_ => new decimal[assets.Count])];
        this.costs = [.. this.portfolioIndex.Select(_ => new decimal[assets.Count])];
    }

    public DateOnly? FirstDay => this.transactions.Count > 0 ? this.transactions[0].Day : null;

    public DateOnly? FirstSelectedDay => this.transactions.Find(transaction => this.portfolioIds.Contains(transaction.PortfolioId))?.Day;

    public decimal Deposits { get; private set; }

    public decimal Withdrawals { get; private set; }

    public decimal Invested { get; private set; }

    public List<Guid> UnpairedTransfers { get; } = [];

    /// <summary>
    /// The value of the day of each selected transfer without its other side, confirmed or not; none where an asset
    /// had no price.
    /// </summary>
    public Dictionary<Guid, decimal?> TransferValues { get; } = [];

    public IReadOnlyList<Guid> AssetsWithoutPrice => [.. this.withoutPrice.Select(asset => this.assets[asset].Id)];

    /// <summary>
    /// Books the day's transactions after its prices; answers what came into and went out of the selection, at its
    /// value of the day. An unpaired transfer is counted only <paramref name="inRange"/>.
    /// </summary>
    public Flows BookDay(DateOnly day, bool inRange)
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

        decimal inflow = 0;
        decimal outflow = 0;

        foreach (var transaction in ordered)
        {
            var (transactionInflow, transactionOutflow) = this.Book(transaction, inRange);

            inflow += transactionInflow;
            outflow += transactionOutflow;
        }

        return new Flows(inflow, outflow);
    }

    /// <summary>
    /// The value of the selection at the last booked day, and whether every asset it holds had a price; one without
    /// counts zero and is noted when <paramref name="noteWithoutPrice"/>.
    /// </summary>
    public Valuation Value(bool noteWithoutPrice)
    {
        decimal value = 0;
        var complete = true;

        foreach (var (portfolioId, portfolio) in this.portfolioIndex)
        {
            if (!this.portfolioIds.Contains(portfolioId))
                continue;

            for (var asset = 0; asset < this.assets.Count; asset++)
            {
                var quantity = this.quantities[portfolio][asset];

                if (quantity == 0)
                    continue;

                if (this.czkPrices[asset] is { } czkPrice)
                {
                    value += quantity * czkPrice;
                }
                else
                {
                    complete = false;

                    if (noteWithoutPrice)
                        this.withoutPrice.Add(asset);
                }
            }
        }

        return new Valuation(value, complete);
    }

    private Flows Book(HistoryTransaction transaction, bool inRange)
    {
        if (transaction.Kind == TransactionKind.StockSplit)
            return this.Split(transaction);

        var pairedTransferOutId = this.PairedTransferOutId(transaction);

        var dust = transaction.Kind == TransactionKind.TransferIn && pairedTransferOutId is null && this.Dust(transaction);
        var (market, costMoved) = this.BookEntries(transaction, pairedTransferOutId, dust);

        if (!this.portfolioIds.Contains(transaction.PortfolioId) || dust)
            return new Flows(0, 0);

        var otherPortfolioId = transaction.Kind switch
        {
            TransactionKind.TransferOut => this.transferIns.GetValueOrDefault(transaction.Id)?.PortfolioId,
            TransactionKind.TransferIn => pairedTransferOutId is { } transferOutId ? this.transferOutPortfolios[transferOutId] : null,
            TransactionKind.Deposit or TransactionKind.Withdrawal or TransactionKind.Buy or TransactionKind.Sell or TransactionKind.CurrencyExchange
                or TransactionKind.Dividend or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.Interest
                or TransactionKind.StockSplit or TransactionKind.Reward or TransactionKind.Exchange or TransactionKind.Vesting => null,
            _ => throw new UnreachableException(),
        };
        var transfer = transaction.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn;

        if (transfer && otherPortfolioId is null)
            this.TransferValues[transaction.Id] = this.Priced(transaction) ? market : null;

        if (transfer && otherPortfolioId is null && inRange && !transaction.Confirmed)
            this.UnpairedTransfers.Add(transaction.Id);

        // A transfer within the selection changes nothing; an unpaired one is a deposit or a withdrawal at its value of the day.
        if (transfer && otherPortfolioId is { } other && this.portfolioIds.Contains(other))
            return new Flows(0, 0);

        var (deposit, withdrawal, inflow, outflow, invested) = transaction.Kind switch
        {
            TransactionKind.Deposit or TransactionKind.Vesting => (market, 0m, market, 0m, market),
            TransactionKind.TransferIn when otherPortfolioId is null => (market, 0m, market, 0m, market),
            TransactionKind.Withdrawal => (0m, market, 0m, market, -market),
            TransactionKind.TransferOut when otherPortfolioId is null => (0m, market, 0m, market, -market),
            TransactionKind.TransferIn => (0m, 0m, market, 0m, costMoved),
            TransactionKind.TransferOut => (0m, 0m, 0m, market, -costMoved),
            TransactionKind.Buy or TransactionKind.Sell or TransactionKind.CurrencyExchange or TransactionKind.Dividend
                or TransactionKind.CapitalReturn or TransactionKind.Fee or TransactionKind.Interest or TransactionKind.StockSplit
                or TransactionKind.Reward or TransactionKind.Exchange => (0m, 0m, 0m, 0m, 0m),
            _ => throw new UnreachableException(),
        };

        this.Deposits += deposit;
        this.Withdrawals += withdrawal;
        this.Invested += invested;

        return new Flows(inflow, outflow);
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
    private Flows Split(HistoryTransaction transaction)
    {
        var quantity = this.quantities[this.portfolioIndex[transaction.PortfolioId]];

        foreach (var entry in transaction.Entries)
            quantity[this.assetIndex[entry.AssetId]] += entry.Quantity;

        return new Flows(0, 0);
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
        var cost = this.costs[portfolio];

        var transferred = pairedTransferOutId is { } transferOutId ? this.transferredCosts.GetValueOrDefault(transferOutId) : null;
        var brought = transferred is null ? null : this.Brought(transaction, transferred);
        var taken = transaction.Kind == TransactionKind.TransferOut && this.transferIns.ContainsKey(transaction.Id)
            ? new Dictionary<int, decimal>()
            : null;

        decimal market = 0;
        decimal costMoved = 0;
        decimal costGiven = 0;

        // What goes away first, so an exchange knows the cost it gave.
        foreach (var entry in transaction.Entries.OrderBy(static entry => entry.Quantity))
        {
            var asset = this.assetIndex[entry.AssetId];

            var entryMarket = Math.Abs(entry.Quantity) * (this.czkPrices[asset] ?? 0);

            market += entryMarket;

            if (this.cash[asset])
            {
                // Cash carries no cost; it moves at its value of the day.
                costMoved += entryMarket;
                costGiven += entry.Quantity < 0 ? entryMarket : 0;

                if (entry.Quantity < 0)
                    taken?[asset] = taken.GetValueOrDefault(asset) + entryMarket;
            }
            else if (entry.Quantity < 0)
            {
                var held = quantity[asset];
                var share = held > -entry.Quantity ? cost[asset] * -entry.Quantity / held : cost[asset];

                cost[asset] -= share;
                costMoved += share;
                costGiven += share;

                taken?[asset] = taken.GetValueOrDefault(asset) + share;
            }
            else if (entry.Quantity > 0)
            {
                var added = this.AddedCost(transaction, entryMarket, costGiven, brought?.GetValueOrDefault(asset, entryMarket) ?? (dust ? 0 : entryMarket));

                cost[asset] += added;
                costMoved += added;
            }

            quantity[asset] += entry.Quantity;
        }

        if (taken is not null)
            this.transferredCosts[transaction.Id] = taken;

        return new BookedEntries(market, costMoved);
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
                or TransactionKind.Reward => 0,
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
    /// The source's prices, and on a day the source has none for an asset, the price of its trades that day: the cash
    /// paid or received in the asset's quote currency per piece, over all of them.
    /// </summary>
    private static List<HistoryPrice> WithTradePrices(IReadOnlyList<HistoryPrice> prices, IReadOnlyList<HistoryTransaction> transactions, IReadOnlyList<HistoryAsset> assets, Dictionary<Guid, int> indexOfAsset)
    {
        var sourceDays = prices
            .Select(static price => (price.AssetId, price.Day))
            .ToHashSet();
        var trades = new Dictionary<(Guid AssetId, DateOnly Day), (decimal Cash, decimal Pieces)>();

        foreach (var transaction in transactions.Where(static transaction => transaction.Kind is TransactionKind.Buy or TransactionKind.Sell))
        {
            if (transaction.Entries is not [var first, var second])
                continue;

            var (piece, cash) = assets[indexOfAsset[first.AssetId]].Kind == AssetKind.Currency ? (second, first) : (first, second);
            var asset = assets[indexOfAsset[piece.AssetId]];
            var priced = asset.Kind != AssetKind.Currency && asset.QuoteAssetId == cash.AssetId && piece.Quantity != 0 && cash.Quantity != 0;
            var key = (piece.AssetId, transaction.Day);

            if (!priced || sourceDays.Contains(key))
                continue;

            var (paid, pieces) = trades.GetValueOrDefault(key);
            trades[key] = (paid + Math.Abs(cash.Quantity), pieces + Math.Abs(piece.Quantity));
        }

        return [.. prices, .. trades.Select(static trade => new HistoryPrice(trade.Key.AssetId, trade.Key.Day, trade.Value.Cash / trade.Value.Pieces))];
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

        return
        [
            .. transactions
                .Select(transaction => pairDays.TryGetValue(transaction.TransferOutTransactionId ?? transaction.Id, out var pairDay) ? transaction with { Day = pairDay } : transaction)
                .Where(transaction => transaction.Day <= to)
                .OrderBy(static transaction => transaction.Day),
        ];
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
                this.closes[asset] = rows[this.pricePointers[asset]].Close;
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
    /// The market value of the entries in CZK and the cost a transfer carried with them.
    /// </summary>
    private readonly record struct BookedEntries(decimal Market, decimal CostMoved);
}
