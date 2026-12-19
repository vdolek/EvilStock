namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// Splits the daily profit of the selected portfolios by currency part, taken from the ledger's booked days. What was
/// held overnight moves with its price and with the ČNB rate of its currency; a transaction adds its value of the day
/// minus the investment it makes to the part it belongs to.
/// </summary>
internal sealed class CurrencyEffects
{
    private readonly InvestmentLedger ledger;

    private readonly IReadOnlySet<Guid> portfolioIds;

    private readonly List<int> portfolios;

    private readonly string?[] keys;

    // The currency asset of each asset in a foreign currency outside crypto, -1 for the rest.
    private readonly int[] currencies;

    private readonly Dictionary<string, int> currencyOfKey = [with(StringComparer.Ordinal)];

    private readonly decimal[] quantities;

    private readonly decimal[] values;

    private readonly decimal?[] rates;

    private readonly Dictionary<string, decimal> profits = [with(StringComparer.Ordinal)];

    private readonly Dictionary<string, decimal> incomes = [with(StringComparer.Ordinal)];

    private readonly Dictionary<string, decimal> effects = [with(StringComparer.Ordinal)];

    private readonly Dictionary<string, List<decimal>> effectDays = [with(StringComparer.Ordinal)];

    private readonly Dictionary<string, decimal?> ratesFrom = [with(StringComparer.Ordinal)];

    private readonly List<decimal> totalDays = [];

    private readonly bool fromStart;

    private bool started;

    public CurrencyEffects(InvestmentLedger ledger, IReadOnlySet<Guid> portfolioIds, string?[] keys, DateOnly? from)
    {
        this.ledger = ledger;
        this.fromStart = from is null || ledger.FirstDayOf(portfolioIds) is not { } first || from <= first;
        this.portfolioIds = portfolioIds;
        this.portfolios = ledger.PortfolioIndexes(portfolioIds);
        this.keys = keys;
        this.quantities = new decimal[ledger.AssetCount];
        this.values = new decimal[ledger.AssetCount];
        this.rates = new decimal?[ledger.AssetCount];

        for (var asset = 0; asset < ledger.AssetCount; asset++)
        {
            if (ledger.Asset(asset).Kind == AssetKind.Currency && keys[asset] is { } key && !string.Equals(key, AssetCurrency.Koruna, StringComparison.Ordinal))
                this.currencyOfKey.TryAdd(key, asset);
        }

        this.currencies = new int[ledger.AssetCount];

        for (var asset = 0; asset < ledger.AssetCount; asset++)
            this.currencies[asset] = this.keys[asset] is { } key && this.currencyOfKey.TryGetValue(key, out var currency) ? currency : -1;

        foreach (var key in this.currencyOfKey.Keys)
            this.effectDays[key] = [];
    }

    /// <summary>
    /// Takes a day the ledger booked; counts it from the first day of the range.
    /// </summary>
    public void BookDay(List<BookedTransaction> booked, bool inRange)
    {
        if (inRange && !this.started)
            this.Start();

        if (inRange)
            this.Count(booked);

        this.Hold();

        if (!inRange)
            return;

        foreach (var (key, currency) in this.currencyOfKey)
        {
            if (this.ratesFrom[key] is null)
                this.ratesFrom[key] = this.ledger.CzkPrice(currency);
        }

        decimal total = 0;

        foreach (var (key, days) in this.effectDays)
        {
            var effect = this.effects.GetValueOrDefault(key);

            days.Add(effect);
            total += effect;
        }

        this.totalDays.Add(total);
    }

    /// <summary>
    /// The effect over the range; the parts in the order of <paramref name="order"/>, then any other with a profit.
    /// </summary>
    public CurrencyEffect Result(IReadOnlyList<string> order)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var cash = new Dictionary<string, decimal>(StringComparer.Ordinal);

        for (var asset = 0; asset < this.quantities.Length; asset++)
        {
            if (this.quantities[asset] == 0 || this.keys[asset] is not { } key)
                continue;

            counts[key] = counts.GetValueOrDefault(key) + 1;

            if (this.ledger.Asset(asset).Kind == AssetKind.Currency)
                cash[key] = cash.GetValueOrDefault(key) + this.values[asset];
        }

        var ordered = order
            .Concat(this.profits.Keys.Where(key => !order.Contains(key, StringComparer.Ordinal)).Order(StringComparer.Ordinal))
            .ToList();

        var parts = ordered.ConvertAll(key =>
        {
            var foreign = this.currencyOfKey.TryGetValue(key, out var currency);
            var profit = this.profits.GetValueOrDefault(key);
            var income = this.incomes.GetValueOrDefault(key);
            decimal? effect = foreign ? this.effects.GetValueOrDefault(key) : null;

            return new CurrencyEffectPart(
                key,
                counts.GetValueOrDefault(key),
                cash.GetValueOrDefault(key),
                foreign ? this.ratesFrom.GetValueOrDefault(key) : null,
                foreign ? this.ledger.CzkPrice(currency) : null,
                profit,
                profit - income - (effect ?? 0),
                income,
                effect,
                foreign ? this.effectDays[key] : null);
        });

        var totalProfit = parts.Sum(static part => part.Profit);
        var totalIncome = parts.Sum(static part => part.Income);
        var totalEffect = parts.Sum(static part => part.Fx ?? 0);

        return new CurrencyEffect(totalProfit, totalProfit - totalIncome - totalEffect, totalIncome, totalEffect, this.totalDays, parts);
    }

    /// <summary>
    /// The rates at the end of the day before the range.
    /// </summary>
    private void Start()
    {
        this.started = true;

        foreach (var (key, currency) in this.currencyOfKey)
            this.ratesFrom[key] = this.rates[currency];
    }

    /// <summary>
    /// Adds what the day's holding and transactions earned to the parts.
    /// </summary>
    private void Count(List<BookedTransaction> booked)
    {
        var held = (decimal[])this.quantities.Clone();

        foreach (var transaction in booked)
        {
            if (transaction.Transaction.Kind != TransactionKind.StockSplit || !this.portfolioIds.Contains(transaction.Transaction.PortfolioId))
                continue;

            foreach (var entry in transaction.Entries)
                held[entry.Asset] += entry.Quantity;
        }

        for (var asset = 0; asset < held.Length; asset++)
        {
            if ((held[asset] == 0 && this.quantities[asset] == 0) || this.keys[asset] is not { } key)
                continue;

            var holding = (held[asset] * (this.ledger.CzkPrice(asset) ?? 0)) - this.values[asset];

            this.profits[key] = this.profits.GetValueOrDefault(key) + holding;

            if (this.currencies[asset] is var currency and >= 0
                && held[asset] != 0
                && this.Price(asset) is { } price
                && this.ledger.CzkPrice(currency) is { } rate
                && this.rates[currency] is { } previousRate)
            {
                this.effects[key] = this.effects.GetValueOrDefault(key) + (held[asset] * price * (rate - previousRate));
            }
        }

        foreach (var transaction in booked)
            this.Count(transaction);
    }

    /// <summary>
    /// Adds the transaction's value of the day minus the investment it makes to the part it belongs to; payouts, fees and
    /// currency exchanges are income and fees, and so is the fee of a trade.
    /// </summary>
    private void Count(BookedTransaction booked)
    {
        var transaction = booked.Transaction;

        if (transaction.Kind == TransactionKind.StockSplit || !this.portfolioIds.Contains(transaction.PortfolioId))
            return;

        var invested = SelectionTotals.InvestedChange(booked, this.portfolioIds);

        // A range after the selection's first transaction counts a transfer across it at its value of the day, an asset
        // without a price at its cost.
        if (transaction.Kind is TransactionKind.TransferIn or TransactionKind.TransferOut)
        {
            if (this.fromStart || (booked.OtherPortfolioId is { } other && this.portfolioIds.Contains(other)))
                this.CountTransfer(booked, invested);
            else if (booked.OtherPortfolioId is not null)
                this.CountUnpricedEntries(booked);

            return;
        }

        var market = booked.Entries.Sum(static entry => Math.Sign(entry.Quantity) * entry.Market);
        var result = market - invested;
        var fee = transaction.Kind is TransactionKind.Buy or TransactionKind.Sell ? this.FeeValue(booked) : 0;

        if (result == 0 && fee == 0)
            return;

        var key = this.Home(booked);

        this.profits[key] = this.profits.GetValueOrDefault(key) + result;

        var income = transaction.Kind is TransactionKind.Dividend or TransactionKind.CapitalReturn or TransactionKind.Interest or TransactionKind.Reward
            or TransactionKind.StakingReward or TransactionKind.Fee or TransactionKind.CurrencyExchange
                ? result
                : -fee;

        this.incomes[key] = this.incomes.GetValueOrDefault(key) + income;
    }

    /// <summary>
    /// Adds each moved asset's value of the day minus its share of the investment to its own part.
    /// </summary>
    private void CountTransfer(BookedTransaction booked, decimal invested)
    {
        var costs = booked.Entries.Sum(static entry => Math.Abs(entry.Cost));
        var markets = booked.Entries.Sum(static entry => entry.Market);

        foreach (var entry in booked.Entries)
        {
            var result = (Math.Sign(entry.Quantity) * entry.Market) - Portion(invested, Math.Abs(entry.Cost), costs, entry.Market, markets);

            if (result == 0)
                continue;

            var key = this.keys[entry.Asset] ?? AssetCurrency.Koruna;

            this.profits[key] = this.profits.GetValueOrDefault(key) + result;
        }
    }

    /// <summary>
    /// Adds each moved asset without a price its value of the day minus its cost.
    /// </summary>
    private void CountUnpricedEntries(BookedTransaction booked)
    {
        foreach (var entry in booked.Entries)
        {
            if (this.ledger.CzkPrice(entry.Asset) is not null || entry.Cost == 0)
                continue;

            var key = this.keys[entry.Asset] ?? AssetCurrency.Koruna;

            this.profits[key] = this.profits.GetValueOrDefault(key) + (Math.Sign(entry.Quantity) * (entry.Market - Math.Abs(entry.Cost)));
        }
    }

    /// <summary>
    /// An entry's portion of a transfer's investment: by its cost, by its value where nothing has a cost.
    /// </summary>
    private static decimal Portion(decimal invested, decimal cost, decimal costs, decimal market, decimal markets)
    {
        if (costs != 0)
            return invested * cost / costs;

        return markets != 0 ? invested * market / markets : 0;
    }

    /// <summary>
    /// The fee of a trade at its value of the day, in the currency of the trade's cash.
    /// </summary>
    private decimal FeeValue(BookedTransaction booked)
    {
        if (booked.Transaction.Fee is not { } fee)
            return 0;

        var cash = booked.Entries.FirstOrDefault(entry => this.ledger.Asset(entry.Asset).Kind == AssetKind.Currency);

        return cash == default ? 0 : fee * (this.ledger.CzkPrice(cash.Asset) ?? 0);
    }

    /// <summary>
    /// The part a transaction's result belongs to: the asset a payout comes from, else an asset that is not cash, a
    /// foreign currency, the koruna; what is received before what is given, then the higher value.
    /// </summary>
    private string Home(BookedTransaction booked)
    {
        if (booked.Transaction.Kind is TransactionKind.Dividend or TransactionKind.CapitalReturn
            && booked.Transaction.SubjectAssetId is { } subjectAssetId
            && this.ledger.IndexOf(subjectAssetId) is { } subject
            && this.keys[subject] is { } subjectKey)
        {
            return subjectKey;
        }

        var key = booked.Entries
            .Where(entry => this.keys[entry.Asset] is not null)
            .OrderBy(entry => this.Rank(entry.Asset))
            .ThenByDescending(static entry => entry.Quantity > 0)
            .ThenByDescending(static entry => entry.Market)
            .Select(entry => this.keys[entry.Asset])
            .FirstOrDefault();

        return key ?? AssetCurrency.Koruna;
    }

    private int Rank(int asset)
    {
        if (this.ledger.Asset(asset).Kind != AssetKind.Currency)
            return 0;

        return this.currencies[asset] >= 0 ? 1 : 2;
    }

    /// <summary>
    /// The price of a piece of the asset in its currency: one for cash.
    /// </summary>
    private decimal? Price(int asset)
    {
        return this.ledger.Asset(asset).Kind == AssetKind.Currency ? 1 : this.ledger.Close(asset);
    }

    /// <summary>
    /// What the selected portfolios hold at the end of the day, its value and the rate of each currency.
    /// </summary>
    private void Hold()
    {
        Array.Clear(this.quantities);

        foreach (var portfolio in this.portfolios)
        {
            foreach (var asset in this.ledger.Assets(portfolio))
                this.quantities[asset] += this.ledger.Holding(portfolio, asset).Quantity;
        }

        for (var asset = 0; asset < this.quantities.Length; asset++)
        {
            this.values[asset] = this.quantities[asset] * (this.ledger.CzkPrice(asset) ?? 0);
            this.rates[asset] = this.ledger.CzkPrice(asset);
        }
    }
}
