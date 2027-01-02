using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// Synthetic transactions and prices of three portfolios over <see cref="Days"/> days, the same for the same seed:
/// deposits, trades, dividends, fees, interest, exchanges, withdrawals, splits and paired transfers, never beyond what a
/// portfolio holds.
/// </summary>
internal sealed class RandomWorld
{
    private const int Days = 430;

    private static readonly Guid Czk = Id(1);

    private static readonly Guid Eur = Id(2);

    private static readonly Guid Usd = Id(3);

    private static readonly Guid CzkFund = Id(11);

    private static readonly Guid EurFund = Id(12);

    private static readonly Guid Stock = Id(13);

    private static readonly Guid Coin = Id(14);

    // A coin bought for crowns or received as a reward; its source starts late or never.
    private static readonly Guid Token = Id(15);

    private static readonly Guid[] Currencies = [Czk, Eur, Usd];

    private static readonly Guid[] Securities = [CzkFund, EurFund, Stock, Coin];

    // The first price and the deviation of a day's log return of everything quoted.
    private static readonly Quoted[] QuotedAssets =
    [
        new(Eur, 25, 0.004),
        new(Usd, 23, 0.006),
        new(CzkFund, 100, 0.009),
        new(EurFund, 80, 0.011),
        new(Stock, 150, 0.02),
        new(Coin, 2000, 0.045),
    ];

    private readonly Random random;

    private readonly List<HistoryPrice> prices = [];

    private readonly List<HistoryTransaction> transactions = [];

    private readonly Dictionary<Guid, double> levels = QuotedAssets.ToDictionary(static asset => asset.Id, static asset => asset.First);

    private readonly Dictionary<Guid, decimal> closes = new() { [Czk] = 1 };

    private readonly Dictionary<(Guid PortfolioId, Guid AssetId), decimal> held = [];

    // Securities already moved on the day; one move a day keeps the order of the day's kinds from overdrawing.
    private readonly HashSet<Guid> moved = [];

    private readonly int[] starts;

    private readonly DateOnly splitDay;

    // Every third world holds the token; its own random numbers leave the other worlds as they are.
    private readonly Random? tokenRandom;

    private readonly DateOnly? tokenPriced;

    private int transactionCount;

    public RandomWorld(int seed)
    {
        this.random = new Random((seed * 104729) + 17);
        int[] later = [this.random.Next(20, 60), this.random.Next(0, 30)];
        this.starts = [0, .. later];
        this.splitDay = this.First.AddDays((Days / 2) + this.random.Next(-20, 20));

        while (IsWeekend(this.splitDay))
            this.splitDay = this.splitDay.AddDays(1);

        if (seed % 3 == 0)
        {
            this.tokenRandom = new Random((seed * 7919) + 3);
            this.tokenPriced = seed % 2 == 0 ? this.First.AddDays(this.tokenRandom.Next(100, 300)) : null;
        }

        for (var day = this.First.AddDays(-7); day <= this.Last; day = day.AddDays(1))
            this.Generate(day);
    }

    public static IReadOnlyList<HistoryAsset> Assets { get; } =
    [
        new(Czk, AssetKind.Currency, QuoteAssetId: null, "CZK"),
        new(Eur, AssetKind.Currency, Czk, "EUR"),
        new(Usd, AssetKind.Currency, Czk, "USD"),
        new(CzkFund, AssetKind.Fund, Czk, "CZKFUND"),
        new(EurFund, AssetKind.Fund, Eur, "EURFUND"),
        new(Stock, AssetKind.Stock, Usd, "STOCK"),
        new(Coin, AssetKind.Crypto, Usd, "COIN"),
        new(Token, AssetKind.Crypto, Usd, "TOKEN"),
    ];

    public static IReadOnlyList<Guid> PortfolioIds { get; } = [Id(101), Id(102), Id(103)];

    public DateOnly First { get; } = new(2025, 3, 3);

    public DateOnly Last => this.First.AddDays(Days - 1);

    public IReadOnlyList<HistoryPrice> Prices => this.prices;

    public IReadOnlyList<HistoryTransaction> Transactions => this.transactions;

    private static Guid Id(int number)
    {
        return Guid.Parse(string.Create(CultureInfo.InvariantCulture, $"00000000-0000-0000-0000-{number:D12}"));
    }

    private static bool IsWeekend(DateOnly day)
    {
        return day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
    }

    private static decimal Cents(double value)
    {
        return Math.Round((decimal)value, 2, MidpointRounding.ToEven);
    }

    private static decimal Pieces(double value)
    {
        return Math.Round((decimal)value, 6, MidpointRounding.ToEven);
    }

    private static Guid QuoteOf(Guid assetId)
    {
        return Assets.Single(asset => asset.Id == assetId).QuoteAssetId!.Value;
    }

    private void Generate(DateOnly day)
    {
        this.Price(day);

        if (day < this.First)
            return;

        this.moved.Clear();

        if (day == this.splitDay)
            this.Split(day);

        for (var index = 0; index < PortfolioIds.Count; index++)
        {
            var age = day.DayNumber - this.First.DayNumber - this.starts[index];

            if (age < 0)
                continue;

            this.Act(day, PortfolioIds[index], age == 0);

            if (this.tokenRandom is { } numbers)
                this.ActOnToken(day, PortfolioIds[index], numbers);
        }
    }

    /// <summary>
    /// Only the coin trades on a weekend; the stock's price halves on the day of its split.
    /// </summary>
    private void Price(DateOnly day)
    {
        foreach (var asset in QuotedAssets)
        {
            if (IsWeekend(day) && asset.Id != Coin)
                continue;

            var gauss = Math.Sqrt(-2 * Math.Log(1 - this.random.NextDouble())) * Math.Cos(2 * Math.PI * this.random.NextDouble());

            this.levels[asset.Id] *= Math.Exp((asset.Deviation * gauss) + 0.0003);

            if (asset.Id == Stock && day == this.splitDay)
                this.levels[asset.Id] /= 2;

            this.closes[asset.Id] = Math.Round((decimal)this.levels[asset.Id], asset.Id == Eur || asset.Id == Usd ? 3 : 4, MidpointRounding.ToEven);
            this.prices.Add(new HistoryPrice(asset.Id, day, this.closes[asset.Id]));
        }

        if (day >= this.tokenPriced)
            this.prices.Add(new HistoryPrice(Token, day, 2 + (day.Day / 100m)));
    }

    private void ActOnToken(DateOnly day, Guid portfolioId, Random numbers)
    {
        var amount = Pieces(1 + (numbers.NextDouble() * 100));
        var action = numbers.NextDouble();

        if (action < 0.01)
        {
            this.Add(portfolioId, day, TransactionKind.Reward, new HistoryEntry(Token, amount));
        }
        else if (action < 0.02 && this.Held(portfolioId, Czk) > 500)
        {
            this.Add(portfolioId, day, TransactionKind.Buy, new HistoryEntry(Czk, -500), new HistoryEntry(Token, amount));
        }
        else if (action < 0.025 && this.Held(portfolioId, Czk) > 500)
        {
            // Bought and sold the same day: the quantity of the token does not change.
            this.Add(portfolioId, day, TransactionKind.Buy, new HistoryEntry(Czk, -500), new HistoryEntry(Token, amount));
            this.Add(portfolioId, day, TransactionKind.Sell, new HistoryEntry(Token, -amount), new HistoryEntry(Czk, 400));
        }
    }

    private void Split(DateOnly day)
    {
        this.moved.Add(Stock);

        foreach (var portfolioId in PortfolioIds)
        {
            var quantity = this.Held(portfolioId, Stock);

            if (quantity > 0)
                this.Add(portfolioId, day, TransactionKind.StockSplit, new HistoryEntry(Stock, quantity));
        }
    }

    private void Act(DateOnly day, Guid portfolioId, bool opening)
    {
        if (opening || this.Happens(0.08))
            this.Deposit(day, portfolioId);

        if (this.Happens(0.12))
            this.Buy(day, portfolioId);

        if (this.Happens(0.05))
            this.Sell(day, portfolioId);

        if (!IsWeekend(day) && this.Happens(0.03))
            this.Dividend(day, portfolioId);

        if (this.Happens(0.02))
            this.Fee(day, portfolioId);

        if (this.Happens(0.01))
            this.Interest(day, portfolioId);

        if (this.Happens(0.05))
            this.Exchange(day, portfolioId);

        if (this.Happens(0.03))
            this.Withdraw(day, portfolioId);

        if (this.Happens(0.035))
            this.Transfer(day, portfolioId);
    }

    private void Deposit(DateOnly day, Guid portfolioId)
    {
        var currency = this.Happens(0.6) ? Czk : this.Pick([Eur, Usd]);
        var amount = Cents((1000 + (this.random.NextDouble() * 49000)) / (double)this.closes[currency]);

        this.Add(portfolioId, day, TransactionKind.Deposit, new HistoryEntry(currency, amount));
    }

    private void Buy(DateOnly day, Guid portfolioId)
    {
        var security = this.Pick(Securities);
        var currency = QuoteOf(security);

        if (!this.Trades(day, security) || this.Held(portfolioId, currency) <= 50)
            return;

        var spend = this.Part(this.Held(portfolioId, currency), 0.2, 1);
        var fee = this.Happens(0.3) ? Cents((double)spend * 0.002) : 0;
        var quantity = Pieces((double)(spend - fee) / this.TradePrice(security));

        if (quantity <= 0)
            return;

        this.Add(portfolioId, day, TransactionKind.Buy, new HistoryEntry(currency, -spend), new HistoryEntry(security, quantity));
        this.SetFee(fee);
        this.moved.Add(security);
    }

    private void Sell(DateOnly day, Guid portfolioId)
    {
        var security = this.Pick(Securities);
        var quantity = this.Held(portfolioId, security);

        if (!this.Trades(day, security) || quantity <= 0)
            return;

        if (!this.Happens(0.25))
            quantity = Pieces((double)quantity * (0.1 + (0.8 * this.random.NextDouble())));

        if (quantity <= 0)
            return;

        var proceeds = Cents((double)quantity * this.TradePrice(security));
        var fee = this.Happens(0.3) ? Cents((double)proceeds * 0.002) : 0;

        this.Add(portfolioId, day, TransactionKind.Sell, new HistoryEntry(security, -quantity), new HistoryEntry(QuoteOf(security), proceeds - fee));
        this.SetFee(fee);
        this.moved.Add(security);
    }

    private void Dividend(DateOnly day, Guid portfolioId)
    {
        var security = this.Pick([CzkFund, EurFund, Stock]);
        var amount = Cents((double)this.Held(portfolioId, security) * (double)this.closes[security] * 0.006);

        if (amount <= 0)
            return;

        this.Add(portfolioId, day, TransactionKind.Dividend, new HistoryEntry(QuoteOf(security), amount));
        this.transactions[^1] = this.transactions[^1] with { SubjectAssetId = security };
    }

    private void Fee(DateOnly day, Guid portfolioId)
    {
        var currency = this.Pick(Currencies);
        var amount = Math.Min(this.Held(portfolioId, currency), Cents(1 + (this.random.NextDouble() * 40)));

        if (amount > 0)
            this.Add(portfolioId, day, TransactionKind.Fee, new HistoryEntry(currency, -amount));
    }

    private void Interest(DateOnly day, Guid portfolioId)
    {
        var currency = this.Pick(Currencies);

        if (this.Held(portfolioId, currency) > 100)
            this.Add(portfolioId, day, TransactionKind.Interest, new HistoryEntry(currency, Cents((double)this.Held(portfolioId, currency) * 0.001)));
    }

    private void Exchange(DateOnly day, Guid portfolioId)
    {
        var from = this.Pick(Currencies);
        var to = this.Pick(Currencies);

        if (from == to || this.Held(portfolioId, from) <= 100)
            return;

        var amount = this.Part(this.Held(portfolioId, from), 0.2, 1);
        var received = Cents((double)amount * (double)this.closes[from] / (double)this.closes[to] * (1 - (0.004 * this.random.NextDouble())));

        if (received > 0)
            this.Add(portfolioId, day, TransactionKind.CurrencyExchange, new HistoryEntry(from, -amount), new HistoryEntry(to, received));
    }

    private void Withdraw(DateOnly day, Guid portfolioId)
    {
        var currency = this.Pick(Currencies);
        var amount = this.Held(portfolioId, currency);

        if (amount <= 10)
            return;

        if (!this.Happens(0.3))
            amount = this.Part(amount, 0.1, 0.9);

        this.Add(portfolioId, day, TransactionKind.Withdrawal, new HistoryEntry(currency, -amount));
    }

    /// <summary>
    /// The two sides of a transfer in either order, as an import may give them.
    /// </summary>
    private void Transfer(DateOnly day, Guid portfolioId)
    {
        var target = this.Pick(PortfolioIds);
        var cash = this.Happens(0.25);
        var asset = cash ? this.Pick(Currencies) : this.Pick(Securities);
        var quantityHeld = this.Held(portfolioId, asset);
        var targetStarted = day.DayNumber - this.First.DayNumber >= this.starts[PortfolioIds.ToList().IndexOf(target)];

        if (target == portfolioId || !targetStarted || quantityHeld <= 0 || (!cash && this.moved.Contains(asset)))
            return;

        var quantity = quantityHeld;

        if (!this.Happens(0.3))
            quantity = cash ? Cents((double)quantityHeld * this.random.NextDouble()) : Pieces((double)quantityHeld * this.random.NextDouble());

        if (quantity <= 0)
            return;

        this.Add(portfolioId, day, TransactionKind.TransferOut, new HistoryEntry(asset, -quantity));

        var transferOutId = this.transactions[^1].Id;

        this.Add(target, day, TransactionKind.TransferIn, new HistoryEntry(asset, quantity));
        this.transactions[^1] = this.transactions[^1] with { TransferOutTransactionId = transferOutId };

        if (this.Happens(0.5))
            (this.transactions[^2], this.transactions[^1]) = (this.transactions[^1], this.transactions[^2]);

        if (!cash)
            this.moved.Add(asset);
    }

    private void Add(Guid portfolioId, DateOnly day, TransactionKind kind, params HistoryEntry[] entries)
    {
        this.transactions.Add(new HistoryTransaction(Id(1000 + this.transactionCount++), portfolioId, day, kind, TransferOutTransactionId: null, Confirmed: false, entries));

        foreach (var entry in entries)
            this.held[(portfolioId, entry.AssetId)] = this.Held(portfolioId, entry.AssetId) + entry.Quantity;
    }

    private void SetFee(decimal fee)
    {
        if (fee > 0)
            this.transactions[^1] = this.transactions[^1] with { Fee = fee };
    }

    private decimal Held(Guid portfolioId, Guid assetId)
    {
        return this.held.GetValueOrDefault((portfolioId, assetId));
    }

    private bool Trades(DateOnly day, Guid security)
    {
        return (!IsWeekend(day) || security == Coin) && !this.moved.Contains(security);
    }

    private double TradePrice(Guid security)
    {
        return (double)this.closes[security] * (1 + ((this.random.NextDouble() - 0.5) * 0.01));
    }

    private decimal Part(decimal of, double least, double most)
    {
        return Cents((double)of * (least + ((most - least) * this.random.NextDouble())));
    }

    private bool Happens(double probability)
    {
        return this.random.NextDouble() < probability;
    }

    private Guid Pick(IReadOnlyList<Guid> ids)
    {
        return ids[this.random.Next(ids.Count)];
    }

    private sealed record Quoted(Guid Id, double First, double Deviation);
}
