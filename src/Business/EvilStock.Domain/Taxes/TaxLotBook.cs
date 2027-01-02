using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The lots of each account and asset, oldest first, as the ledger books the transactions.
/// </summary>
internal sealed class TaxLotBook(InvestmentLedger ledger, IReadOnlyList<HistoryAsset> assets, IReadOnlyDictionary<Guid, Guid> accounts)
{
    private readonly Dictionary<Guid, HistoryAsset> assetsById = assets.ToDictionary(static asset => asset.Id);

    private readonly Dictionary<LotKey, List<TaxLot>> lots = [];

    // The lots each paired transfer out took, for its transfer in.
    private readonly Dictionary<Guid, Transit> inTransit = [];

    // A spin-off or a merger moves the account's lots once, whichever of its transactions comes first.
    private readonly HashSet<Guid> reorganized = [];

    public List<TaxDisposal> Disposals { get; } = [];

    public List<TaxGrant> Grants { get; } = [];

    public List<TaxReward> Rewards { get; } = [];

    public List<TaxWarning> Warnings { get; } = [];

    public List<TaxLot> OpenLots()
    {
        return this.lots.Values
            .SelectMany(static held => held)
            .OrderBy(static lot => lot.Acquired)
            .ToList();
    }

    public void Book(BookedTransaction booked)
    {
        var transaction = booked.Transaction;

        Action book = transaction.Kind switch
        {
            TransactionKind.Buy or TransactionKind.Sell or TransactionKind.Exchange or TransactionKind.CurrencyExchange => () => this.Trade(transaction),
            TransactionKind.Deposit or TransactionKind.Withdrawal or TransactionKind.Dividend or TransactionKind.CapitalReturn
                or TransactionKind.Interest or TransactionKind.Fee or TransactionKind.Reward or TransactionKind.StakingReward
                or TransactionKind.Vesting => () => this.Move(transaction),
            TransactionKind.TransferOut => () => this.Leave(booked),
            TransactionKind.TransferIn => () => this.Enter(booked),
            TransactionKind.StockSplit => () => this.SplitOrReorganize(transaction),
            _ => throw new UnreachableException(),
        };

        book();
    }

    /// <summary>
    /// Pieces received at their value of the day; pieces given leave without income.
    /// </summary>
    private void Move(HistoryTransaction transaction)
    {
        this.AcquireAtValue(transaction);
        this.Outflow(transaction, warn: false);
    }

    /// <summary>
    /// A paired transfer out takes the lots along; an unpaired one is an outflow.
    /// </summary>
    private void Leave(BookedTransaction booked)
    {
        var transaction = booked.Transaction;

        if (booked.OtherPortfolioId is null)
        {
            this.Outflow(transaction, warn: !transaction.Confirmed);
            return;
        }

        this.inTransit[transaction.Id] = new Transit(
            transaction,
            this.Given(transaction)
                .SelectMany(entry => this.Take(transaction, entry.AssetId, -entry.Quantity))
                .ToList());
    }

    /// <summary>
    /// A paired transfer in brings the lots along; dust costs nothing, a confirmed transfer in costs its value of the
    /// day, and an unconfirmed one has an unknown cost.
    /// </summary>
    private void Enter(BookedTransaction booked)
    {
        var transaction = booked.Transaction;

        if (booked.OtherPortfolioId is not null)
        {
            this.Arrive(transaction);
        }
        else if (booked.Dust)
        {
            foreach (var entry in this.Received(transaction))
                this.Add(transaction, entry.AssetId, entry.Quantity, new TaxAmount(this.CurrencyOf(entry.AssetId), 0));
        }
        else if (transaction.Confirmed)
        {
            this.AcquireAtValue(transaction);
        }
        else
        {
            foreach (var entry in this.Received(transaction))
            {
                this.Add(transaction, entry.AssetId, entry.Quantity, cost: null);
                this.Warn(TaxWarningKind.UnpairedInflow, transaction, entry.AssetId);
            }
        }
    }

    /// <summary>
    /// A buy makes lots of what it paid; a sale disposes for its cash and fee; an exchange of pieces for pieces disposes
    /// for the value of the day of what it received, which makes lots at that value.
    /// </summary>
    private void Trade(HistoryTransaction transaction)
    {
        var given = this.Given(transaction);
        var received = this.Received(transaction);

        if (given.Count > 0 && received.Count > 0)
        {
            this.Exchange(transaction, given, received);
        }
        else if (given.Count > 0)
        {
            var cash = this.Cash(transaction, positive: true);
            var fee = cash is not null && transaction.Fee is { } amount ? new TaxAmount(cash.CurrencyId, amount) : null;
            var income = cash is null ? null : cash with { Amount = cash.Amount + (fee?.Amount ?? 0) };
            var weights = this.Weights(given);

            for (var index = 0; index < given.Count; index++)
            {
                this.Dispose(
                    transaction,
                    TaxDisposalKind.Sale,
                    given[index],
                    Scaled(income, weights[index]) ?? this.Value(given[index].AssetId, -given[index].Quantity),
                    Scaled(fee, weights[index]));
            }
        }
        else if (received.Count > 0)
        {
            var paid = this.Cash(transaction, positive: false);
            var weights = this.Weights(received);

            for (var index = 0; index < received.Count; index++)
                this.Add(transaction, received[index].AssetId, received[index].Quantity, Scaled(paid, weights[index]) ?? this.ValueOrWarn(transaction, received[index]));
        }
    }

    private void Exchange(HistoryTransaction transaction, List<HistoryEntry> given, List<HistoryEntry> received)
    {
        var values = received.ConvertAll(entry => this.ValueOrWarn(transaction, entry));

        foreach (var (entry, value) in received.Zip(values))
            this.Add(transaction, entry.AssetId, entry.Quantity, value);

        // Cash received with the pieces and the fee count in korunas.
        var cash = transaction.Entries.Where(entry => entry.Quantity > 0 && !this.Lotted(entry.AssetId)).ToList();
        var fee = transaction.Fee is { } amount && (this.Cash(transaction, positive: true) ?? this.Cash(transaction, positive: false)) is { } paid
            ? new TaxAmount(paid.CurrencyId, amount)
            : null;
        var income = values.Count == 1 && cash.Count == 0 && fee is null
            ? values[0]
            : this.CzkValue([.. received, .. cash, .. fee is null ? [] : new[] { new HistoryEntry(fee.CurrencyId, fee.Amount) }]);
        var weights = this.Weights(given);

        for (var index = 0; index < given.Count; index++)
            this.Dispose(transaction, TaxDisposalKind.Exchange, given[index], Scaled(income, weights[index]), Scaled(fee, weights[index]));
    }

    /// <summary>
    /// A paired transfer in: the lots of the same asset move to the receiving account with their day and cost; what
    /// went out and did not arrive is an exchange where another asset arrived, an outflow otherwise.
    /// </summary>
    private void Arrive(HistoryTransaction transaction)
    {
        // The ledger books a paired transfer out right before its transfer in.
        var transit = this.inTransit[transaction.TransferOutTransactionId!.Value];
        var carried = transit.Lots;

        this.inTransit.Remove(transit.TransferOut.Id);

        var other = this.Carry(transaction, carried);
        var left = carried.FindAll(static lot => lot.Quantity > 0);
        var values = other.ConvertAll(entry => this.ValueOrWarn(transaction, entry));

        foreach (var (entry, value) in other.Zip(values))
            this.Add(transaction, entry.AssetId, entry.Quantity, value);

        if (left.Count == 0)
            return;

        var kind = other.Count > 0 ? TaxDisposalKind.Exchange : TaxDisposalKind.Outflow;
        TaxAmount? income = null;

        if (kind == TaxDisposalKind.Exchange)
            income = values.Count == 1 ? values[0] : this.CzkValue(other);

        var leftByAsset = left
            .GroupBy(static lot => lot.AssetId)
            .Select(static group => new HistoryEntry(group.Key, -group.Sum(static lot => lot.Quantity)))
            .ToList();
        var weights = this.Weights(leftByAsset);

        for (var index = 0; index < leftByAsset.Count; index++)
        {
            var entry = leftByAsset[index];

            this.Disposals.Add(new TaxDisposal(
                transit.TransferOut.Id,
                transit.TransferOut.PortfolioId,
                accounts[transit.TransferOut.PortfolioId],
                transit.TransferOut.Day,
                kind,
                entry.AssetId,
                -entry.Quantity,
                Scaled(income, weights[index]),
                Fee: null,
                left.FindAll(lot => lot.AssetId == entry.AssetId)));
        }
    }

    /// <summary>
    /// Moves the carried lots of each received asset to the receiving account, leaving the rest in
    /// <paramref name="carried"/>; answers the received assets nothing was carried of.
    /// </summary>
    private List<HistoryEntry> Carry(HistoryTransaction transaction, List<TaxLot> carried)
    {
        var accountId = accounts[transaction.PortfolioId];
        var other = new List<HistoryEntry>();

        foreach (var entry in this.Received(transaction))
        {
            if (!carried.Exists(lot => lot.AssetId == entry.AssetId))
            {
                other.Add(entry);
                continue;
            }

            var remaining = entry.Quantity;

            for (var index = 0; index < carried.Count && remaining > 0; index++)
            {
                if (carried[index].AssetId != entry.AssetId || carried[index].Quantity == 0)
                    continue;

                var moved = Math.Min(carried[index].Quantity, remaining);
                var divided = Divide(carried[index], moved);

                carried[index] = divided.Rest;
                this.Insert(divided.Taken with { AccountId = accountId });
                remaining -= moved;
            }

            if (remaining > 0)
                this.Add(transaction, entry.AssetId, remaining, this.ValueOrWarn(transaction, entry with { Quantity = remaining }));
        }

        return other;
    }

    /// <summary>
    /// Pieces received at their value of the day.
    /// </summary>
    private void AcquireAtValue(HistoryTransaction transaction)
    {
        foreach (var entry in this.Received(transaction))
        {
            var value = this.ValueOrWarn(transaction, entry);

            this.Add(transaction, entry.AssetId, entry.Quantity, value, granted: transaction.Kind == TransactionKind.Vesting);

            if (transaction.Kind == TransactionKind.Vesting)
                this.Grants.Add(new TaxGrant(transaction.Id, accounts[transaction.PortfolioId], entry.AssetId, transaction.Day, entry.Quantity, value));
            else if (RewardKind(transaction.Kind) is { } kind)
                this.Rewards.Add(new TaxReward(transaction.Id, transaction.PortfolioId, transaction.Day, kind, value));
        }
    }

    private static TaxRewardKind? RewardKind(TransactionKind kind)
    {
        if (kind == TransactionKind.StakingReward)
            return TaxRewardKind.Staking;

        return kind == TransactionKind.Reward ? TaxRewardKind.Gift : null;
    }

    private void Outflow(HistoryTransaction transaction, bool warn)
    {
        foreach (var entry in this.Given(transaction))
        {
            this.Dispose(transaction, TaxDisposalKind.Outflow, entry, income: null, fee: null);

            if (warn)
                this.Warn(TaxWarningKind.UnpairedOutflow, transaction, entry.AssetId);
        }
    }

    private void SplitOrReorganize(HistoryTransaction transaction)
    {
        if (transaction.Corporate is not { } corporate)
            this.Split(transaction);
        else if (this.reorganized.Add(corporate.EventId))
            this.Reorganize(transaction, corporate);
    }

    /// <summary>
    /// The lots of the new asset take their cost from the lots of the old one, and their day of acquisition where the
    /// event keeps it; a merger takes the old lots away, oldest first.
    /// </summary>
    private void Reorganize(HistoryTransaction transaction, CorporateAction corporate)
    {
        var accountId = accounts[transaction.PortfolioId];
        List<TaxLot> sources;

        if (corporate.Kind == CorporateEventKind.Merger)
        {
            sources = this.Take(transaction, corporate.FromAssetId, corporate.FromQuantity);
        }
        else
        {
            var held = this.lots.GetValueOrDefault(new LotKey(accountId, corporate.FromAssetId)) ?? [];

            sources = held.ConvertAll(lot => lot with { Cost = Scaled(lot.Cost, corporate.CostShare) });

            for (var index = 0; index < held.Count; index++)
                held[index] = held[index] with { Cost = Scaled(held[index].Cost, 1 - corporate.CostShare) };
        }

        var total = sources.Sum(static lot => lot.Quantity);

        if (total == 0)
        {
            this.Add(transaction, corporate.ToAssetId, corporate.ToQuantity, cost: null);
            this.Warn(TaxWarningKind.MissingLots, transaction, corporate.FromAssetId);
            return;
        }

        var remaining = corporate.ToQuantity;

        for (var index = 0; index < sources.Count; index++)
        {
            // The last lot takes the rest, so the lots add up to the pieces credited exactly.
            var pieces = index == sources.Count - 1 ? remaining : corporate.ToQuantity * sources[index].Quantity / total;
            var acquired = corporate.KeepsAcquisitionDay ? sources[index].Acquired : transaction.Day;

            remaining -= pieces;
            this.Insert(new TaxLot(accountId, corporate.ToAssetId, acquired, pieces, sources[index].Cost));
        }
    }

    /// <summary>
    /// The lots keep their cost; their pieces grow by the ratio of the split.
    /// </summary>
    private void Split(HistoryTransaction transaction)
    {
        foreach (var entry in transaction.Entries)
        {
            if (!this.lots.TryGetValue(new LotKey(accounts[transaction.PortfolioId], entry.AssetId), out var held))
                continue;

            var before = held.Sum(static lot => lot.Quantity);

            if (before == 0)
                continue;

            var after = before + entry.Quantity;
            decimal scaled = 0;

            // The last lot takes the rest, so the lots add up to the position exactly.
            for (var index = 0; index < held.Count - 1; index++)
            {
                held[index] = held[index] with { Quantity = held[index].Quantity * after / before };
                scaled += held[index].Quantity;
            }

            held[^1] = held[^1] with { Quantity = after - scaled };
        }
    }

    private void Dispose(HistoryTransaction transaction, TaxDisposalKind kind, HistoryEntry entry, TaxAmount? income, TaxAmount? fee)
    {
        var taken = this.Take(transaction, entry.AssetId, -entry.Quantity);

        if (kind != TaxDisposalKind.Outflow && income is null)
            this.Warn(TaxWarningKind.MissingPrice, transaction, entry.AssetId);

        this.Disposals.Add(new TaxDisposal(
            transaction.Id,
            transaction.PortfolioId,
            accounts[transaction.PortfolioId],
            transaction.Day,
            kind,
            entry.AssetId,
            -entry.Quantity,
            income,
            fee,
            taken));
    }

    /// <summary>
    /// Takes the oldest lots for the pieces; where the lots hold fewer, the rest has an unknown cost and the day of the
    /// transaction.
    /// </summary>
    private List<TaxLot> Take(HistoryTransaction transaction, Guid assetId, decimal quantity)
    {
        var accountId = accounts[transaction.PortfolioId];
        var held = this.lots.GetValueOrDefault(new LotKey(accountId, assetId)) ?? [];
        var taken = new List<TaxLot>();
        var remaining = quantity;

        while (remaining > 0 && held.Count > 0)
        {
            var moved = Math.Min(held[0].Quantity, remaining);
            var divided = Divide(held[0], moved);

            taken.Add(divided.Taken);
            remaining -= moved;

            if (divided.Rest.Quantity == 0)
                held.RemoveAt(0);
            else
                held[0] = divided.Rest;
        }

        if (remaining > 0)
        {
            taken.Add(new TaxLot(accountId, assetId, transaction.Day, remaining, Cost: null));
            this.Warn(TaxWarningKind.MissingLots, transaction, assetId);
        }

        return taken;
    }

    private void Add(HistoryTransaction transaction, Guid assetId, decimal quantity, TaxAmount? cost, bool granted = false)
    {
        this.Insert(new TaxLot(accounts[transaction.PortfolioId], assetId, transaction.Day, quantity, cost) { Granted = granted });
    }

    /// <summary>
    /// Places the lot after every lot acquired on or before its day.
    /// </summary>
    private void Insert(TaxLot lot)
    {
        var key = new LotKey(lot.AccountId, lot.AssetId);

        if (!this.lots.TryGetValue(key, out var held))
        {
            held = [];
            this.lots[key] = held;
        }

        var index = held.FindLastIndex(other => other.Acquired <= lot.Acquired);

        held.Insert(index + 1, lot);
    }

    private void Warn(TaxWarningKind kind, HistoryTransaction transaction, Guid assetId)
    {
        this.Warnings.Add(new TaxWarning(kind, transaction.Id, transaction.Day, accounts[transaction.PortfolioId], assetId));
    }

    /// <summary>
    /// The stocks, funds and coins the transaction gives away.
    /// </summary>
    private List<HistoryEntry> Given(HistoryTransaction transaction)
    {
        return transaction.Entries.Where(entry => entry.Quantity < 0 && this.Lotted(entry.AssetId)).ToList();
    }

    private List<HistoryEntry> Received(HistoryTransaction transaction)
    {
        return transaction.Entries.Where(entry => entry.Quantity > 0 && this.Lotted(entry.AssetId)).ToList();
    }

    private bool Lotted(Guid assetId)
    {
        return this.assetsById[assetId].Kind is AssetKind.Stock or AssetKind.Fund or AssetKind.Crypto;
    }

    /// <summary>
    /// The cash the transaction received or paid in its first currency of that direction.
    /// </summary>
    private TaxAmount? Cash(HistoryTransaction transaction, bool positive)
    {
        var entries = transaction.Entries
            .Where(entry => this.assetsById[entry.AssetId].Kind == AssetKind.Currency && (entry.Quantity > 0) == positive && entry.Quantity != 0)
            .ToList();

        if (entries.Count == 0)
            return null;

        var currencyId = entries[0].AssetId;

        return new TaxAmount(
            currencyId,
            Math.Abs(entries
                .Where(entry => entry.AssetId == currencyId)
                .Sum(static entry => entry.Quantity)));
    }

    private TaxAmount? ValueOrWarn(HistoryTransaction transaction, HistoryEntry entry)
    {
        var value = this.Value(entry.AssetId, entry.Quantity);

        if (value is null)
            this.Warn(TaxWarningKind.MissingPrice, transaction, entry.AssetId);

        return value;
    }

    /// <summary>
    /// The value of the day of the pieces in the currency their price leads to.
    /// </summary>
    private TaxAmount? Value(Guid assetId, decimal quantity)
    {
        var asset = this.assetsById[assetId];
        var amount = quantity;

        while (asset.Kind != AssetKind.Currency)
        {
            if (ledger.IndexOf(asset.Id) is not { } index || ledger.Close(index) is not { } close || asset.QuoteAssetId is not { } quoteAssetId)
                return null;

            amount *= close;
            asset = this.assetsById[quoteAssetId];
        }

        return new TaxAmount(asset.Id, amount);
    }

    /// <summary>
    /// The value of the day of several assets together, in korunas.
    /// </summary>
    private TaxAmount? CzkValue(List<HistoryEntry> entries)
    {
        decimal total = 0;

        foreach (var entry in entries)
        {
            if (ledger.IndexOf(entry.AssetId) is not { } index || ledger.CzkPrice(index) is not { } price)
                return null;

            total += entry.Quantity * price;
        }

        return new TaxAmount(this.Koruna(), total);
    }

    private Guid Koruna()
    {
        return this.assetsById.Values.First(static asset => asset.Kind == AssetKind.Currency && asset.QuoteAssetId is null).Id;
    }

    private Guid CurrencyOf(Guid assetId)
    {
        var asset = this.assetsById[assetId];

        while (asset.Kind != AssetKind.Currency && asset.QuoteAssetId is { } quoteAssetId)
            asset = this.assetsById[quoteAssetId];

        return asset.Id;
    }

    /// <summary>
    /// The share of each entry in their value of the day in korunas; equal shares where one has no price.
    /// </summary>
    private List<decimal> Weights(List<HistoryEntry> entries)
    {
        if (entries.Count == 1)
            return [1];

        var values = entries.ConvertAll(entry => ledger.IndexOf(entry.AssetId) is { } index && ledger.CzkPrice(index) is { } price ? Math.Abs(entry.Quantity) * price : (decimal?)null);
        var total = values.Sum(static value => value ?? 0);

        if (values.Exists(static value => value is null) || total == 0)
            return entries.ConvertAll(_ => 1m / entries.Count);

        return values.ConvertAll(value => value!.Value / total);
    }

    private static TaxAmount? Scaled(TaxAmount? amount, decimal share)
    {
        return amount is null ? null : amount with { Amount = amount.Amount * share };
    }

    /// <summary>
    /// Splits the lot into the pieces taken and the rest, each with its share of the cost.
    /// </summary>
    private static DividedLot Divide(TaxLot lot, decimal pieces)
    {
        if (pieces == lot.Quantity)
            return new DividedLot(lot, lot with { Quantity = 0, Cost = lot.Cost is null ? null : lot.Cost with { Amount = 0 } });

        var takenCost = lot.Cost is null ? null : lot.Cost with { Amount = lot.Cost.Amount * pieces / lot.Quantity };
        var restCost = lot.Cost is null ? null : lot.Cost with { Amount = lot.Cost.Amount - takenCost!.Amount };

        return new DividedLot(lot with { Quantity = pieces, Cost = takenCost }, lot with { Quantity = lot.Quantity - pieces, Cost = restCost });
    }

    private sealed record LotKey(Guid AccountId, Guid AssetId);

    private sealed record DividedLot(TaxLot Taken, TaxLot Rest);

    private sealed record Transit(HistoryTransaction TransferOut, List<TaxLot> Lots);
}
