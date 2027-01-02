using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using EvilBrains.EvilStock.Domain.Trading212;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// Stores what a download read into the Trading 212 account and checks the result against the source; the caller
/// holds a database transaction.
/// </summary>
internal sealed class Trading212Store(
    ApplicationDbContext dbContext,
    ITrading212Client client,
    IOptions<Trading212Options> options,
    IOptions<DownloadOptions> downloads,
    ICnbClient cnb,
    IImportRunRecorder runs) : ITrading212Store
{
    // London quotes in pence; the asset is priced in pounds.
    private const string Pence = "GBX";

    private const string StockPrefix = "stock:";

    private const string Koruna = "CZK";

    private const int RateDays = 10;

    private static readonly JsonSerializerOptions BookedJson = new() { Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) } };

    private List<Trading212TradableInstrument>? listed;

    private Exception? listFailure;

    private readonly List<CnbRate> rates = [];

    public async Task<Account?> FindAccount(string name, CancellationToken token)
    {
        return await dbContext.Accounts
            .AsNoTracking()
            .SingleOrDefaultAsync(account => account.Platform == Platform.Trading212 && account.Name == name, token);
    }

    public async Task<HashSet<string>> ListDedupeKeys(Guid accountId, CancellationToken token)
    {
        var keys = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey != null)
            .Select(static transaction => transaction.DedupeKey!)
            .ToListAsync(token);

        var unstored = await this.UnstoredRecords(accountId)
            .Select(static record => record.SourceKey!)
            .ToListAsync(token);

        return keys
            .Concat(unstored)
            .ToHashSet(StringComparer.Ordinal);
    }

    public async Task ReadInstruments(Trading212Read read, CancellationToken token)
    {
        if (read.Orders.Count == 0 && !await this.BareAssets().AnyAsync(token))
            return;

        try
        {
            this.listed = await client.ListInstruments(token);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TimeoutException or TaskCanceledException && !token.IsCancellationRequested)
        {
            this.listFailure = exception;
        }
    }

    public async Task ReadRates(Account? account, Trading212Read read, CancellationToken token)
    {
        this.rates.Clear();

        var deposits = Trading212Booking
            .FractionalDeposits(read.Transactions.Select(static item => item.Value).ToArray(), read.ReadTransactions)
            .ToList();

        if (deposits.Count == 0)
            return;

        var stored = account is null ? [] : await this.ListPayouts(account.Id, token);

        // A rate holds until the next one, so the first days of a year take the last of the year before.
        var years = deposits.Select(static deposit => PragueCalendar.Day(deposit.DateTime))
            .Concat(read.Dividends.Select(static item => PragueCalendar.Day(item.Value.PaidOn)))
            .Concat(stored.Select(static payout => payout.Day))
            .SelectMany(static day => new[] { day.AddDays(-RateDays).Year, day.Year })
            .Distinct()
            .Order()
            .ToList();

        try
        {
            foreach (var year in years)
                this.rates.AddRange(await cnb.GetYearRates(year, token));
        }
        catch (Exception exception) when (SourceFailures.Is(exception))
        {
            // The booking warns about each deposit it cannot check.
            this.rates.Clear();
        }
    }

    public async Task<Trading212Saved> Save(Account? account, Trading212Read read, DateTime started, List<string> warnings, CancellationToken token)
    {
        var settings = options.Value;
        var run = runs.Start(DataSource.Trading212, account?.Id, started);

        var instruments = Instruments(read);
        var assets = await this.FindAssets(instruments.Values, token);
        await this.FillTickers(token);
        var tickersByAsset = assets.ToDictionary(static pair => pair.Value.Id, static pair => pair.Key);
        var portfolios = account is null ? [] : await this.ListPortfolios(account.Id, token);
        var kinds = await this.FindKinds(read, assets, token);
        read = await this.AddSkippedFills(account, read, kinds, token);

        var booking = await this.Book(account, read, portfolios, tickersByAsset, kinds, token);

        var remembered = account is null ? [] : await this.ListUnstoredWarnings(account.Id, read, token);

        warnings.AddRange(booking.Warnings);
        warnings.AddRange(booking.Unstored
            .DistinctBy(static unstored => unstored.RawKey, StringComparer.Ordinal)
            .Select(static unstored => unstored.Warning));

        if (booking.Transactions.Count > 0 || booking.Unstored.Count > 0)
        {
            if (account is null)
            {
                account = new Account { Platform = Platform.Trading212, Name = settings.AccountName };
                dbContext.Accounts.Add(account);
            }

            await this.AddTransactions(account.Id, booking, read, run, portfolios, new ResolvedInstruments(assets, instruments, kinds), token);
        }

        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        if (read.Pies is not null && account is not null)
            await this.RenamePies(read.Pies, await this.ListPortfolios(account.Id, token), token);

        // Fills left for the next run are already in the account's state; a split not yet found changes the pieces.
        if (account is not null && !read.Unsettled && !await this.AwaitsSplits(account.Id, token))
        {
            warnings.AddRange(Trading212Reconciliation.Compare(new Trading212ReconciliationInput(
                await this.ListBalances(account.Id, tickersByAsset, token),
                read.Pies ?? [],
                read.Pies is not null,
                read.Positions,
                read.Summary,
                settings.CashPortfolioName)));
        }

        // A row is an item of a history or a split; the cash moves of a Pie come with it.
        // The repeated warnings come last, so the run's own fit first.
        warnings.AddRange(remembered);

        var newRows = NewRows(booking);

        await runs.FinishForAccount(run, account?.Id, newRows, warnings, token);

        return new Trading212Saved(run.Id, newRows, warnings.Count);
    }

    /// <summary>
    /// Whether the account holds an asset without prices from Yahoo that no price download has reached yet; the price
    /// download stores its splits with its prices.
    /// </summary>
    private async Task<bool> AwaitsSplits(Guid accountId, CancellationToken token)
    {
        if (!downloads.Value.Enabled)
            return false;

        // A price download starts with its run of ČNB and lists its assets after it; its run of Yahoo is saved last.
        var lastYahoo = await dbContext.ImportRuns
            .Where(static run => run.Source == DataSource.Yahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        var reachedUntil = await dbContext.ImportRuns
            .Where(run => run.Source == DataSource.Cnb && run.Started <= lastYahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        return await dbContext.Entries.AnyAsync(
            entry => entry.Transaction!.Portfolio!.AccountId == accountId
                && entry.Asset!.PriceSource == PriceSource.Yahoo
                && !dbContext.Prices.Any(price => price.AssetId == entry.AssetId)
                && (reachedUntil == null || entry.Asset.Created > reachedUntil),
            token);
    }

    /// <summary>
    /// The items of a history and the splits stored; the cash moves of a Pie come with them.
    /// </summary>
    private static int NewRows(Trading212BookingResult booking)
    {
        return booking.Transactions
            .Select(static transaction => transaction.RawKey ?? transaction.DedupeKey)
            .Distinct(StringComparer.Ordinal)
            .Count();
    }

    private async Task<Trading212BookingResult> Book(Account? account, Trading212Read read, List<PortfolioRow> portfolios, Dictionary<Guid, string> tickersByAsset, Dictionary<string, AssetKind?> kinds, CancellationToken token)
    {
        var holdings = account is null ? [] : await this.ListHoldings(account.Id, portfolios, tickersByAsset, token);
        var known = account is null ? [] : await this.ListDedupeKeys(account.Id, token);
        var unsupported = kinds
            .Where(static pair => pair.Value is null)
            .Select(static pair => pair.Key)
            .ToHashSet(StringComparer.Ordinal);

        return Trading212Booking.Book(new Trading212BookingInput(
            read.Orders.Select(static item => item.Value).ToArray(),
            read.Dividends.Select(static item => item.Value).ToArray(),
            read.Transactions.Select(static item => item.Value).ToArray(),
            read.ReadTransactions,
            Compositions(read.Pies, holdings),
            holdings,
            await this.ListSplits(tickersByAsset, known, token),
            unsupported,
            account is null ? [] : await this.ListCashHeld(portfolios, tickersByAsset, token),
            account is null ? [] : await this.ListPayouts(account.Id, token),
            this.CzkRate));
    }

    private async Task<List<Trading212Payout>> ListPayouts(Guid accountId, CancellationToken token)
    {
        return await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.Kind == TransactionKind.Dividend)
            .SelectMany(static transaction => transaction.Entries, static (transaction, entry) => new Trading212Payout(transaction.Day, entry.Quantity, entry.Asset!.Symbol, transaction.GrossAmount, transaction.GrossAsset!.Symbol))
            .ToListAsync(token);
    }

    private decimal? CzkRate(string currency, DateOnly day)
    {
        if (string.Equals(currency, Koruna, StringComparison.Ordinal))
            return 1;

        var valid = this.rates.Where(rate => string.Equals(rate.CurrencyCode, currency, StringComparison.Ordinal) && rate.Day <= day && rate.Day >= day.AddDays(-RateDays));

        return valid.MaxBy(static rate => rate.Day)?.Rate;
    }

    /// <summary>
    /// The instruments the read names that the cash portfolio holds.
    /// </summary>
    private async Task<HashSet<string>> ListCashHeld(List<PortfolioRow> portfolios, Dictionary<Guid, string> tickersByAsset, CancellationToken token)
    {
        if (this.CashPortfolio(portfolios) is not { } cash)
            return [];

        var assetIds = tickersByAsset.Keys.ToList();

        var held = await dbContext.Entries
            .Where(entry => entry.Transaction!.PortfolioId == cash.Id && assetIds.Contains(entry.AssetId))
            .GroupBy(static entry => entry.AssetId)
            .Where(static group => group.Sum(static entry => entry.Quantity) != 0)
            .Select(static group => group.Key)
            .ToListAsync(token);

        return held
            .Select(id => tickersByAsset[id])
            .ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// The portfolio without an external id, the one named as the cash portfolio first.
    /// </summary>
    private PortfolioRow? CashPortfolio(List<PortfolioRow> portfolios)
    {
        return portfolios.Find(portfolio => portfolio.ExternalId is null && string.Equals(portfolio.Name, options.Value.CashPortfolioName, StringComparison.Ordinal))
            ?? portfolios.Find(static portfolio => portfolio.ExternalId is null);
    }

    /// <summary>
    /// Every instrument the read names, by ticker.
    /// </summary>
    private static Dictionary<string, Trading212Instrument> Instruments(Trading212Read read)
    {
        return read.Orders
            .Select(static item => item.Value.Order.Instrument)
            .Concat(read.Dividends.Select(static item => item.Value.Instrument))
            .Concat(read.Positions.Select(static position => position.Instrument))
            .DistinctBy(static instrument => instrument.Ticker, StringComparer.Ordinal)
            .ToDictionary(static instrument => instrument.Ticker, StringComparer.Ordinal);
    }

    private static string QuoteCurrency(string currency)
    {
        return string.Equals(currency, Pence, StringComparison.Ordinal) ? "GBP" : currency;
    }

    /// <summary>
    /// The composition the source reports, with what each Pie's portfolio holds.
    /// </summary>
    private static List<Trading212PieComposition> Compositions(IReadOnlyList<Trading212PieDetail>? pies, List<Trading212Holding> holdings)
    {
        var reported = (pies ?? []).SelectMany(static pie => pie.Instruments.Select(instrument => new PieTicker(pie.Settings.Id, instrument.Ticker)));

        var held = holdings
            .Where(static holding => holding.PieId is not null)
            .GroupBy(static holding => new PieTicker(holding.PieId!.Value, holding.Ticker))
            .Where(static group => group.Sum(static holding => holding.Quantity) > 0)
            .Select(static group => group.Key);

        return reported
            .Concat(held)
            .GroupBy(static pair => pair.PieId)
            .OrderBy(static group => group.Key)
            .Select(group => Composition(group.Key, group.Select(static pair => pair.Ticker), pies?.FirstOrDefault(pie => pie.Settings.Id == group.Key)))
            .ToList();
    }

    private static Trading212PieComposition Composition(long pieId, IEnumerable<string> tickers, Trading212PieDetail? reported)
    {
        var created = reported?.Settings.CreationDate is { } seconds ? DateTimeOffset.FromUnixTimeMilliseconds((long)(seconds * 1000)) : (DateTimeOffset?)null;

        var owned = reported?.Instruments
            .GroupBy(static instrument => instrument.Ticker, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Sum(static instrument => instrument.OwnedQuantity), StringComparer.Ordinal);

        return new Trading212PieComposition(pieId, tickers.ToHashSet(StringComparer.Ordinal), created, owned);
    }

    /// <summary>
    /// Every asset of Trading 212 entries without a shown symbol takes its instrument's exchange symbol, else its own;
    /// a failed instrument list leaves them for the next download.
    /// </summary>
    private async Task FillTickers(CancellationToken token)
    {
        var bare = await this.BareAssets()
            .Select(static asset => new BareAsset(asset.Id, asset.Symbol))
            .ToListAsync(token);

        if (bare.Count == 0)
            return;

        List<Trading212TradableInstrument> instruments;

        try
        {
            instruments = await this.ListInstruments(token);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TimeoutException or TaskCanceledException && !token.IsCancellationRequested)
        {
            return;
        }

        foreach (var asset in bare)
        {
            var shown = ExchangeTicker(instruments.Find(instrument => string.Equals(instrument.Ticker, asset.Symbol, StringComparison.Ordinal))) ?? asset.Symbol;

            await dbContext.Assets
                .Where(stored => stored.Id == asset.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.ShownSymbol, shown), token);
        }
    }

    /// <summary>
    /// The assets of Trading 212 entries without a shown symbol.
    /// </summary>
    private IQueryable<Asset> BareAssets()
    {
        return dbContext.Assets
            .Where(asset => asset.ShownSymbol == null
                && asset.Kind != AssetKind.Currency
                && dbContext.Entries.Any(entry => entry.AssetId == asset.Id && entry.Transaction!.Portfolio!.Account!.Platform == Platform.Trading212));
    }

    /// <summary>
    /// The instrument's symbol on its exchange, where it has one that fits.
    /// </summary>
    private static string? ExchangeTicker(Trading212TradableInstrument? instrument)
    {
        var shown = instrument?.ShortName?.Trim();

        return shown is { Length: > 0 and <= Asset.SymbolMaxLength } && !shown.Any(char.IsControl) ? shown : null;
    }

    /// <summary>
    /// The stock or fund of each instrument: the one named by its ticker and found by its ISIN and the currency it is
    /// priced in, else another found so, else the one named by its ticker. An asset serves one ticker.
    /// </summary>
    private async Task<Dictionary<string, Asset>> FindAssets(IEnumerable<Trading212Instrument> instruments, CancellationToken token)
    {
        var list = instruments.ToList();
        var isins = list.ConvertAll(static instrument => instrument.Isin);
        var tickers = list.ConvertAll(static instrument => instrument.Ticker);

        var candidates = await dbContext.Assets
            .AsNoTracking()
            .Include(static asset => asset.QuoteAsset)
            .Where(asset => asset.Kind != AssetKind.Currency && ((asset.Isin != null && isins.Contains(asset.Isin)) || tickers.Contains(asset.Symbol)))
            .OrderBy(static asset => asset.Created)
            .ThenBy(static asset => asset.Id)
            .ToListAsync(token);

        var found = new Dictionary<string, Asset>(StringComparer.Ordinal);

        Func<Trading212Instrument, Asset, bool>[] rules =
        [
            static (instrument, asset) => Matches(instrument, asset) && string.Equals(asset.Symbol, instrument.Ticker, StringComparison.Ordinal),
            Matches,
            static (instrument, asset) => string.Equals(asset.Symbol, instrument.Ticker, StringComparison.Ordinal),
        ];

        foreach (var rule in rules)
        {
            foreach (var instrument in list.Where(instrument => !found.ContainsKey(instrument.Ticker)))
            {
                if (candidates.Find(asset => rule(instrument, asset) && !found.ContainsValue(asset)) is { } asset)
                    found[instrument.Ticker] = asset;
            }
        }

        return found;

        static bool Matches(Trading212Instrument instrument, Asset asset)
        {
            return string.Equals(asset.Isin, instrument.Isin, StringComparison.Ordinal) && string.Equals(asset.QuoteAsset?.Symbol, QuoteCurrency(instrument.Currency), StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The kind of each traded instrument without an asset as the source lists it, a stock where it lists none; none where
    /// it is neither a stock nor an ETF.
    /// </summary>
    private async Task<Dictionary<string, AssetKind?>> FindKinds(Trading212Read read, Dictionary<string, Asset> assets, CancellationToken token)
    {
        var missing = read.Orders
            .Select(static item => item.Value.Order.Instrument.Ticker)
            .Where(ticker => !assets.ContainsKey(ticker))
            .ToHashSet(StringComparer.Ordinal);

        if (missing.Count == 0)
            return [];

        var types = (await this.ListInstruments(token))
            .Where(instrument => missing.Contains(instrument.Ticker))
            .DistinctBy(static instrument => instrument.Ticker, StringComparer.Ordinal)
            .ToDictionary(static instrument => instrument.Ticker, static instrument => instrument.Type, StringComparer.Ordinal);

        return missing.ToDictionary(
            static ticker => ticker,
            // A title the list leaves out, as a delisted one, is a stock.
            ticker => types.GetValueOrDefault(ticker, "STOCK") switch
            {
                "STOCK" => AssetKind.Stock,
                "ETF" => (AssetKind?)AssetKind.Fund,
                _ => null,
            },
            StringComparer.Ordinal);
    }

    /// <summary>
    /// The instruments the source lists, read once per download.
    /// </summary>
    private async Task<List<Trading212TradableInstrument>> ListInstruments(CancellationToken token)
    {
        if (this.listFailure is not null)
            ExceptionDispatchInfo.Throw(this.listFailure);

        return this.listed ??= await client.ListInstruments(token);
    }

    private async Task<List<PortfolioRow>> ListPortfolios(Guid accountId, CancellationToken token)
    {
        return await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId)
            .OrderBy(static portfolio => portfolio.Name)
            .Select(static portfolio => new PortfolioRow(portfolio.Id, portfolio.Name, portfolio.ExternalId))
            .ToListAsync(token);
    }

    /// <summary>
    /// The stored changes of pieces of the instruments the read names.
    /// </summary>
    private async Task<List<Trading212Holding>> ListHoldings(Guid accountId, List<PortfolioRow> portfolios, Dictionary<Guid, string> tickersByAsset, CancellationToken token)
    {
        var assetIds = tickersByAsset.Keys.ToList();

        var entries = await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId && assetIds.Contains(entry.AssetId))
            .Select(static entry => new HoldingRow(entry.Transaction!.PortfolioId, entry.AssetId, entry.Transaction.Day, entry.Quantity))
            .ToListAsync(token);

        var pies = portfolios.ToDictionary(static portfolio => portfolio.Id, static portfolio => PieIdOf(portfolio.ExternalId));

        return entries.ConvertAll(entry => new Trading212Holding(pies[entry.PortfolioId], tickersByAsset[entry.AssetId], entry.Day, entry.Quantity));
    }

    /// <summary>
    /// The splits of the instruments the read names, not booked before.
    /// </summary>
    private async Task<List<Trading212Split>> ListSplits(Dictionary<Guid, string> tickersByAsset, HashSet<string> known, CancellationToken token)
    {
        var assetIds = tickersByAsset.Keys.ToList();

        var splits = await dbContext.Splits
            .Where(split => assetIds.Contains(split.AssetId))
            .OrderBy(static split => split.Day)
            .ThenBy(static split => split.AssetId)
            .Select(static split => new Trading212SplitRow(split.AssetId, split.Day, split.Ratio))
            .ToListAsync(token);

        return splits
            .Select(split => new Trading212Split(tickersByAsset[split.AssetId], split.Day, split.Ratio))
            .Where(split => !known.Contains(string.Create(CultureInfo.InvariantCulture, $"split:{split.Ticker}:{split.Day:yyyy-MM-dd}")))
            .ToList();
    }

    private async Task<List<Trading212Balance>> ListBalances(Guid accountId, Dictionary<Guid, string> tickersByAsset, CancellationToken token)
    {
        var rows = await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId)
            .GroupBy(static entry => new { entry.Transaction!.Portfolio!.ExternalId, entry.AssetId, entry.Asset!.Kind, entry.Asset.Symbol })
            .Select(static group => new BalanceRow(group.Key.ExternalId, group.Key.AssetId, group.Key.Kind, group.Key.Symbol, group.Sum(static entry => entry.Quantity)))
            .ToListAsync(token);

        return rows.ConvertAll(row => row.Kind == AssetKind.Currency
            ? new Trading212Balance(PieIdOf(row.ExternalId), Ticker: null, row.Symbol, row.Quantity)
            : new Trading212Balance(PieIdOf(row.ExternalId), tickersByAsset.GetValueOrDefault(row.AssetId, row.Symbol), Currency: null, row.Quantity));
    }

    private async Task AddTransactions(
        Guid accountId,
        Trading212BookingResult booking,
        Trading212Read read,
        ImportRun run,
        List<PortfolioRow> portfolios,
        ResolvedInstruments instruments,
        CancellationToken token)
    {
        var planned = booking.Transactions;
        var portfolioIds = await this.ResolvePortfolios(accountId, planned, read.Pies, portfolios, token);
        var assetIds = await this.ResolveAssets(planned, instruments, token);
        var raws = RawItems(read);
        var records = new Dictionary<string, RawRecord>(StringComparer.Ordinal);
        var stored = new Dictionary<PlannedTransaction, Transaction>(ReferenceEqualityComparer.Instance);

        foreach (var transaction in planned)
        {
            // A split comes from the stored splits; its record holds what was booked, so a delete takes it back.
            var rawKey = transaction.RawKey ?? string.Create(CultureInfo.InvariantCulture, $"{transaction.DedupeKey}:{transaction.PieId}{transaction.Stock}");

            if (!records.TryGetValue(rawKey, out var raw))
            {
                var content = transaction.RawKey is null ? JsonSerializer.Serialize(transaction, BookedJson) : raws[rawKey];

                raw = new RawRecord { ImportRun = run, Line = records.Count + 1, Content = content };
                records[rawKey] = raw;
            }

            var entity = new Transaction
            {
                PortfolioId = portfolioIds[ExternalIdOf(transaction) ?? ""],
                Day = transaction.Day,
                Kind = transaction.Kind,
                Note = transaction.Note,
                DedupeKey = transaction.DedupeKey,
                TransferOutTransaction = transaction.TransferOut is { } transferOut ? stored[transferOut] : null,
                SubjectAssetId = transaction.SubjectTicker is { } ticker ? SubjectAsset(ticker, assetIds, instruments.Assets) : null,
                Fee = transaction.Fee,
                GrossAmount = transaction.Gross?.Amount,
                GrossAssetId = transaction.Gross is { } gross ? assetIds[gross.Currency] : null,
                RawRecord = raw,
                Entries = transaction.Entries.Select(entry => new Entry { AssetId = assetIds[entry.Ticker ?? entry.Currency!], Quantity = entry.Quantity }).ToList(),
            };

            stored[transaction] = entity;
            dbContext.Transactions.Add(entity);
        }

        var line = records.Count;

        foreach (var unstored in booking.Unstored.DistinctBy(static unstored => unstored.RawKey, StringComparer.Ordinal))
        {
            dbContext.RawRecords.Add(new RawRecord
            {
                ImportRun = run,
                Line = ++line,
                Content = raws[unstored.RawKey],
                SourceKey = unstored.RawKey,
                UnstoredWarning = unstored.Warning[..Math.Min(unstored.Warning.Length, RawRecord.UnstoredWarningMaxLength)],
            });
        }
    }

    /// <summary>
    /// The read with the traded fills that earlier downloads skipped for a title they did not store, of the titles it
    /// trades and now stores; a sale booked without them would leave pieces below zero.
    /// </summary>
    private async Task<Trading212Read> AddSkippedFills(Account? account, Trading212Read read, Dictionary<string, AssetKind?> kinds, CancellationToken token)
    {
        if (account is null)
            return read;

        var tickers = read.Orders
            .Select(static item => item.Value.Order.Instrument.Ticker)
            .Where(ticker => kinds.GetValueOrDefault(ticker, AssetKind.Stock) is not null)
            .ToHashSet(StringComparer.Ordinal);

        var contents = await this.UnstoredRecords(account.Id)
            .Where(static record => record.SourceKey!.StartsWith("order:"))
            .Select(static record => record.Content)
            .ToListAsync(token);

        var skipped = contents
            .Select(static content => new Trading212Item<Trading212OrderItem>(JsonSerializer.Deserialize<Trading212OrderItem>(content, SourceJson.Options)!, content))
            .Where(item => item.Value is { Fill.Type: "TRADE", Order.Side: "BUY" or "SELL" } && tickers.Contains(item.Value.Order.Instrument.Ticker))
            .DistinctBy(static item => item.Value.Fill!.Id);

        return read with { Orders = [.. read.Orders, .. skipped] };
    }

    /// <summary>
    /// The warnings of the items still not stored, but those the read brings back to book.
    /// </summary>
    private async Task<List<string>> ListUnstoredWarnings(Guid accountId, Trading212Read read, CancellationToken token)
    {
        var booked = read.Orders
            .Select(static item => string.Create(CultureInfo.InvariantCulture, $"order:{item.Value.Fill!.Id}"))
            .ToList();

        // An item the user entered as a spin-off or a merger warns no more.
        var entered = await dbContext.CorporateEvents
            .Where(stored => stored.AccountId == accountId)
            .Select(static stored => stored.SourceKeys)
            .ToListAsync(token);

        booked.AddRange(entered.SelectMany(static keys => keys));

        return await this.UnstoredRecords(accountId)
            .Where(record => !booked.Contains(record.SourceKey!))
            .OrderBy(static record => record.ImportRun!.Started)
            .ThenBy(static record => record.Line)
            .Select(static record => record.UnstoredWarning!)
            .ToListAsync(token);
    }

    /// <summary>
    /// The items of the account's downloads that are not deleted, remembered as not stored.
    /// </summary>
    private IQueryable<RawRecord> UnstoredRecords(Guid accountId)
    {
        return dbContext.RawRecords.Where(record => record.ImportRun!.Source == DataSource.Trading212
            && record.ImportRun.AccountId == accountId
            && record.ImportRun.Deleted == null
            && record.UnstoredWarning != null
            && !dbContext.Transactions.Any(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey == record.SourceKey));
    }

    /// <summary>
    /// The asset a dividend's ticker names, or none where the ticker has no asset yet.
    /// </summary>
    private static Guid? SubjectAsset(string ticker, Dictionary<string, Guid> assetIds, Dictionary<string, Asset> assets)
    {
        return assetIds.TryGetValue(ticker, out var id) ? id : assets.GetValueOrDefault(ticker)?.Id;
    }

    /// <summary>
    /// The raw item of each key a planned transaction names.
    /// </summary>
    private static Dictionary<string, string> RawItems(Trading212Read read)
    {
        return read.Orders
            .Select(static item => (Key: string.Create(CultureInfo.InvariantCulture, $"order:{item.Value.Fill!.Id}"), item.Raw))
            .Concat(read.Dividends.Select(static item => (Key: $"dividend:{item.Value.Reference}", item.Raw)))
            .Concat(read.Transactions.Select(static item => (Key: $"transaction:{item.Value.Reference}", item.Raw)))
            .DistinctBy(static item => item.Key, StringComparer.Ordinal)
            .ToDictionary(static item => item.Key, static item => item.Raw, StringComparer.Ordinal);
    }

    /// <summary>
    /// The portfolio of each Pie and of each stock outside Pies the transactions name, keyed by its external id, and the
    /// cash portfolio under an empty key; a missing one is created, a Pie's under its name, a stock's under its name and
    /// ticker.
    /// </summary>
    private async Task<Dictionary<string, Guid>> ResolvePortfolios(Guid accountId, IReadOnlyList<PlannedTransaction> planned, IReadOnlyList<Trading212PieDetail>? pies, List<PortfolioRow> portfolios, CancellationToken token)
    {
        var settings = options.Value;
        var ids = new Dictionary<string, Guid>(StringComparer.Ordinal);
        var names = portfolios
            .Select(static portfolio => portfolio.Name)
            .Append(settings.CashPortfolioName)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var externalId in planned.Select(ExternalIdOf).Distinct(StringComparer.Ordinal))
        {
            if ((externalId is null ? this.CashPortfolio(portfolios) : portfolios.Find(portfolio => string.Equals(portfolio.ExternalId, externalId, StringComparison.Ordinal))) is { } existing)
            {
                ids[externalId ?? ""] = existing.Id;

                continue;
            }

            var name = externalId switch
            {
                null => settings.CashPortfolioName,
                _ when PieIdOf(externalId) is { } pieId => UniqueName(pies?.FirstOrDefault(pie => pie.Settings.Id == pieId)?.Settings.Name, externalId, names),
                _ => await this.StockName(externalId[StockPrefix.Length..], names, token),
            };

            var portfolio = new Portfolio { AccountId = accountId, Name = name, ExternalId = externalId };

            dbContext.Portfolios.Add(portfolio);
            names.Add(name);
            ids[externalId ?? ""] = portfolio.Id;
        }

        return ids;
    }

    /// <summary>
    /// The name of a stock's portfolio: the stock's name and the ticker of its exchange, else its ticker in the source.
    /// </summary>
    private async Task<string> StockName(string ticker, HashSet<string> taken, CancellationToken token)
    {
        var instrument = (await this.ListInstruments(token)).Find(instrument => string.Equals(instrument.Ticker, ticker, StringComparison.Ordinal));
        var name = instrument is { Name: { } stockName, ShortName: { } shortName } ? $"{stockName.Trim()} ({shortName.Trim()})" : ticker;

        return UniqueName(name, ticker, taken);
    }

    /// <summary>
    /// The external id of the portfolio a transaction goes to; none for the cash portfolio.
    /// </summary>
    private static string? ExternalIdOf(PlannedTransaction transaction)
    {
        return transaction switch
        {
            { PieId: { } pieId } => pieId.ToString(CultureInfo.InvariantCulture),
            { Stock: { } stock } => StockPrefix + stock,
            _ => null,
        };
    }

    /// <summary>
    /// A Pie renamed in the source renames its portfolio.
    /// </summary>
    private async Task RenamePies(IReadOnlyList<Trading212PieDetail> pies, List<PortfolioRow> portfolios, CancellationToken token)
    {
        var names = portfolios
            .Select(static portfolio => portfolio.Name)
            .Append(options.Value.CashPortfolioName)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var portfolio in portfolios)
        {
            if (PieIdOf(portfolio.ExternalId) is not { } pieId
                || pies.FirstOrDefault(pie => pie.Settings.Id == pieId) is not { } pie
                || string.Equals(InvestmentName.ParseOrDefault(pie.Settings.Name), portfolio.Name, StringComparison.Ordinal))
            {
                continue;
            }

            names.Remove(portfolio.Name);

            var name = UniqueName(pie.Settings.Name, pieId.ToString(CultureInfo.InvariantCulture), names);

            names.Add(name);

            await dbContext.Portfolios
                .Where(stored => stored.Id == portfolio.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.Name, name), token);
        }
    }

    /// <summary>
    /// The name, or with the id where another portfolio of the account carries it or it is no name.
    /// </summary>
    private static string UniqueName(string? sourceName, string id, HashSet<string> taken)
    {
        var name = sourceName is null ? null : InvestmentName.ParseOrDefault(sourceName);
        var suffix = $" ({id})";

        if (name is not null && !taken.Contains(name))
            return name;

        var stem = name ?? "Pie";

        return stem[..Math.Min(stem.Length, InvestmentName.MaxLength - suffix.Length)] + suffix;
    }

    /// <summary>
    /// The asset of each ticker and currency the transactions name; a missing one is created, a currency priced by
    /// ČNB, an instrument by Yahoo under a symbol found later.
    /// </summary>
    private async Task<Dictionary<string, Guid>> ResolveAssets(IReadOnlyList<PlannedTransaction> planned, ResolvedInstruments resolved, CancellationToken token)
    {
        var (assets, instruments, kinds) = resolved;
        var entries = planned
            .SelectMany(static transaction => transaction.Entries)
            .ToList();

        var tickers = entries
            .Where(static entry => entry.Ticker is not null)
            .Select(static entry => entry.Ticker!)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var currencies = entries
            .Where(static entry => entry.Currency is not null)
            .Select(static entry => entry.Currency!)
            .Concat(planned.Where(static transaction => transaction.Gross is not null).Select(static transaction => transaction.Gross!.Currency))
            .Concat(tickers.Where(ticker => !assets.ContainsKey(ticker)).Select(ticker => QuoteCurrency(instruments[ticker].Currency)))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var currencyAssets = (await CurrencyAssets.Resolve(dbContext, currencies, token)).Assets.ToDictionary(static pair => pair.Key, static pair => pair.Value.Id, StringComparer.Ordinal);

        var ids = new Dictionary<string, Guid>(currencyAssets, StringComparer.Ordinal);

        foreach (var ticker in tickers)
        {
            if (assets.TryGetValue(ticker, out var existing))
            {
                ids[ticker] = existing.Id;

                continue;
            }

            var instrument = instruments[ticker];
            var asset = new Asset
            {
                Kind = kinds[ticker]!.Value,
                Symbol = ticker,
                ShownSymbol = ExchangeTicker((await this.ListInstruments(token)).Find(listed => string.Equals(listed.Ticker, ticker, StringComparison.Ordinal))) ?? ticker,
                Isin = instrument.Isin,
                QuoteAssetId = currencyAssets[QuoteCurrency(instrument.Currency)],
                PriceSource = PriceSource.Yahoo,
            };

            dbContext.Assets.Add(asset);
            ids[ticker] = asset.Id;
        }

        return ids;
    }

    /// <summary>
    /// The Pie of a portfolio; none for the cash portfolio and a stock's.
    /// </summary>
    private static long? PieIdOf(string? externalId)
    {
        return externalId?.StartsWith(StockPrefix, StringComparison.Ordinal) != false ? null : long.Parse(externalId, CultureInfo.InvariantCulture);
    }

    private sealed record PortfolioRow(Guid Id, string Name, string? ExternalId);

    private sealed record PieTicker(long PieId, string Ticker);

    private sealed record BareAsset(Guid Id, string Symbol);

    /// <summary>
    /// The asset found for each ticker, every instrument the read names and the kind of each traded one without an asset.
    /// </summary>
    private sealed record ResolvedInstruments(Dictionary<string, Asset> Assets, Dictionary<string, Trading212Instrument> Instruments, Dictionary<string, AssetKind?> Kinds);

    private sealed record HoldingRow(Guid PortfolioId, Guid AssetId, DateOnly Day, decimal Quantity);

    private sealed record Trading212SplitRow(Guid AssetId, DateOnly Day, decimal Ratio);

    private sealed record BalanceRow(string? ExternalId, Guid AssetId, AssetKind Kind, string Symbol, decimal Quantity);
}
