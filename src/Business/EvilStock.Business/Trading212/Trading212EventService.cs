using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Trading212;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trading212;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// The spin-offs and mergers the download leaves to the user: the fills it does not store, and what the user entered
/// for them.
/// </summary>
internal sealed class Trading212EventService(ApplicationDbContext dbContext, IDistributedLock locks, IOptions<Trading212Options> options) : ITrading212EventService
{
    private const string AssetValue = "asset:";

    private const string TickerValue = "ticker:";

    private const string Buy = "BUY";

    private const string Pence = "GBX";

    private static readonly string[] Distributions = ["SPIN_OFF", "STOCK_DISTRIBUTION", "CUSTOM_STOCK_DISTRIBUTION"];

    private static readonly string[] Acquisitions = ["STOCK_ACQUISITION", "CASH_AND_STOCK_ACQUISITION"];

    public async Task<Trading212EventsItem> ListTrading212Events(CancellationToken token)
    {
        var events = new List<Trading212EventItem>();

        foreach (var account in await this.ListAccounts(token))
        {
            var entered = await dbContext.CorporateEvents
                .AsNoTracking()
                .Where(stored => stored.AccountId == account.Id)
                .ToListAsync(token);
            var fills = await this.ListFills(account.Id, token);
            var waiting = Waiting(fills, entered);

            if (entered.Count == 0 && waiting.Count == 0)
                continue;

            var entries = await this.ListEntries(account.Id, token);
            var titles = await this.ListTitles(fills, token);

            events.AddRange(waiting.Select(group => Item(account, id: null, group.Day, group.Fills, entries, titles, Suggestion(group, entries, titles))));
            events.AddRange(entered.Select(stored => Item(
                account,
                stored.Id,
                stored.Day,
                fills.Where(fill => stored.SourceKeys.Contains(fill.Key, StringComparer.Ordinal)).ToList(),
                entries,
                titles,
                Entered(stored))));
        }

        return new Trading212EventsItem
        {
            Events = events
                .OrderByDescending(static item => item.Day)
                .ThenBy(static item => item.Entry.SourceKeys[0], StringComparer.Ordinal)
                .ToList(),
        };
    }

    public async Task<Trading212EventFailure?> SaveTrading212Event(Guid? eventId, Trading212EventSave entry, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // A download reads what the account holds while it books.
        if (!await locks.TryAcquireForTransaction(LockName.Trading212Download, token))
            return Trading212EventFailure.DownloadRunning;

        if (await this.FindTarget(eventId, entry.SourceKeys, token) is not { } target)
            return Trading212EventFailure.NotFound;

        var entries = (await this.ListEntries(target.Account.Id, token))
            .Where(row => eventId is null || row.EventId != eventId)
            .ToList();
        var holders = Holders(entries, target.Day, entry.FromAssetId);
        var held = holders.Sum(static holder => holder.Quantity);
        var fills = (await this.ListFills(target.Account.Id, token))
            .Where(fill => target.Keys.Contains(fill.Key, StringComparer.Ordinal))
            .ToList();

        if (entry.FromAssetId is not { } fromAssetId || held <= 0)
            return Trading212EventFailure.SourceTitleNotHeld;

        var merger = entry.Kind == CorporateEventKind.Merger;

        if (entry.ToQuantity is not > 0 || (merger && (entry.FromQuantity is not > 0 || entry.FromQuantity > held)) || entry.Cash < 0)
            return Trading212EventFailure.QuantityOutOfRange;

        if (!merger && entry.CostPercent is not (> 0 and < 100))
            return Trading212EventFailure.CostPercentOutOfRange;

        if (await this.ResolveTitle(entry.ToTitle, fills, token) is not { } toAssetId || toAssetId == fromAssetId)
            return Trading212EventFailure.NewTitleUnknown;

        var stored = new CorporateEvent
        {
            Id = eventId ?? Guid.CreateVersion7(),
            AccountId = target.Account.Id,
            Kind = entry.Kind,
            Day = target.Day,
            SourceKeys = [.. target.Keys],
            FromAssetId = fromAssetId,
            ToAssetId = toAssetId,
            FromQuantity = merger ? entry.FromQuantity!.Value : 0,
            ToQuantity = entry.ToQuantity.Value,
            CostShare = merger ? 1 : entry.CostPercent!.Value / 100,
            Cash = merger && entry.Cash > 0 ? entry.Cash : null,
            KeepsAcquisitionDay = entry.KeepsAcquisitionDay,
        };

        if (eventId is not null)
            await dbContext.CorporateEvents.Where(old => old.Id == eventId).ExecuteDeleteAsync(token);

        dbContext.CorporateEvents.Add(stored);
        await this.Book(stored, holders, fills, token);
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        dbContext.ChangeTracker.Clear();

        return null;
    }

    public async Task<Trading212EventFailure?> DeleteTrading212Event(Guid eventId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        if (!await locks.TryAcquireForTransaction(LockName.Trading212Download, token))
            return Trading212EventFailure.DownloadRunning;

        var deleted = await dbContext.CorporateEvents.Where(stored => stored.Id == eventId).ExecuteDeleteAsync(token);

        if (deleted == 0)
            return Trading212EventFailure.NotFound;

        await transaction.CommitAsync(token);

        return null;
    }

    /// <summary>
    /// The transactions of the event, one a portfolio that held the old title, and the cash in the cash portfolio.
    /// </summary>
    private async Task Book(CorporateEvent stored, List<Holder> holders, List<EventFill> fills, CancellationToken token)
    {
        var pieces = holders.ConvertAll(static holder => holder.Quantity);
        var removed = CorporateDistribution.Split(stored.FromQuantity, pieces);
        var added = CorporateDistribution.Split(stored.ToQuantity, pieces);
        var booked = new Dictionary<Guid, List<Entry>>();

        for (var index = 0; index < holders.Count; index++)
        {
            List<Entry> entries = [new Entry { AssetId = stored.ToAssetId, Quantity = added[index] }];

            if (stored.Kind == CorporateEventKind.Merger)
                entries.Add(new Entry { AssetId = stored.FromAssetId, Quantity = -removed[index] });

            booked[holders[index].PortfolioId] = entries;
        }

        if (stored.Cash is { } cash)
        {
            var currency = await this.CashCurrency(fills, stored.FromAssetId, token);
            var currencyId = (await CurrencyAssets.Resolve(dbContext, [currency], token)).Assets[currency].Id;
            var portfolioId = await this.CashPortfolio(stored.AccountId, token) ?? holders[0].PortfolioId;

            if (!booked.TryGetValue(portfolioId, out var entries))
            {
                entries = [];
                booked[portfolioId] = entries;
            }

            entries.Add(new Entry { AssetId = currencyId, Quantity = cash });
        }

        foreach (var (portfolioId, entries) in booked)
        {
            dbContext.Transactions.Add(new Transaction
            {
                PortfolioId = portfolioId,
                Day = stored.Day,
                Kind = TransactionKind.StockSplit,
                DedupeKey = $"event:{stored.Id:N}",
                CorporateEventId = stored.Id,
                Entries = entries,
            });
        }
    }

    private async Task<List<AccountRow>> ListAccounts(CancellationToken token)
    {
        return await dbContext.Accounts
            .Where(static account => account.Platform == Platform.Trading212)
            .OrderBy(static account => account.Name)
            .Select(static account => new AccountRow(account.Id, account.Name))
            .ToListAsync(token);
    }

    /// <summary>
    /// The company events among the fills the account's downloads did not store.
    /// </summary>
    private async Task<List<EventFill>> ListFills(Guid accountId, CancellationToken token)
    {
        var records = await dbContext.RawRecords
            .Where(record => record.ImportRun!.AccountId == accountId && record.UnstoredWarning != null && record.SourceKey!.StartsWith("order:"))
            .OrderBy(static record => record.SourceKey)
            .Select(static record => new { record.SourceKey, record.Content })
            .ToListAsync(token);

        return records
            .Select(static record => new EventFill(record.SourceKey!, JsonSerializer.Deserialize<Trading212OrderItem>(record.Content, SourceJson.Options)!))
            .Where(static fill => fill.Item.Fill is { } item && (Distributions.Contains(item.Type, StringComparer.Ordinal) || Acquisitions.Contains(item.Type, StringComparer.Ordinal)))
            .DistinctBy(static fill => fill.Key, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// The events not entered: a distribution on its own, the items of an acquisition of one day together.
    /// </summary>
    private static List<EventGroup> Waiting(List<EventFill> fills, List<CorporateEvent> entered)
    {
        var covered = entered
            .SelectMany(static stored => stored.SourceKeys)
            .ToHashSet(StringComparer.Ordinal);

        return fills
            .Where(fill => !covered.Contains(fill.Key))
            .GroupBy(static fill => (Day: PragueCalendar.Day(fill.Item.Fill!.FilledAt), Alone: Distributions.Contains(fill.Item.Fill.Type, StringComparer.Ordinal) ? fill.Key : ""))
            .Select(static group => new EventGroup(group.Key.Day, group.Key.Alone.Length > 0 ? CorporateEventKind.SpinOff : CorporateEventKind.Merger, group.ToList()))
            .ToList();
    }

    private async Task<Target?> FindTarget(Guid? eventId, IReadOnlyList<string> keys, CancellationToken token)
    {
        foreach (var account in await this.ListAccounts(token))
        {
            var entered = await dbContext.CorporateEvents
                .AsNoTracking()
                .Where(stored => stored.AccountId == account.Id)
                .ToListAsync(token);

            if (eventId is not null)
            {
                if (entered.Find(stored => stored.Id == eventId) is { } found)
                    return new Target(account, found.Day, found.SourceKeys);

                continue;
            }

            var group = Waiting(await this.ListFills(account.Id, token), entered)
                .Find(candidate => candidate.Fills.Select(static fill => fill.Key).ToHashSet(StringComparer.Ordinal).SetEquals(keys));

            if (group is not null)
                return new Target(account, group.Day, group.Fills.ConvertAll(static fill => fill.Key));
        }

        return null;
    }

    private async Task<List<EntryRow>> ListEntries(Guid accountId, CancellationToken token)
    {
        return await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId && entry.Asset!.Kind != AssetKind.Currency)
            .Select(static entry => new EntryRow(
                entry.Transaction!.PortfolioId,
                entry.AssetId,
                entry.Asset!.ShownSymbol ?? entry.Asset.Symbol,
                entry.Transaction.Day,
                entry.Quantity,
                entry.Transaction.CorporateEventId))
            .ToListAsync(token);
    }

    /// <summary>
    /// The portfolios holding the asset before the day.
    /// </summary>
    private static List<Holder> Holders(List<EntryRow> entries, DateOnly day, Guid? assetId)
    {
        return entries
            .Where(entry => entry.AssetId == assetId && entry.Day < day)
            .GroupBy(static entry => entry.PortfolioId)
            .Select(static group => new Holder(group.Key, group.Sum(static entry => entry.Quantity)))
            .Where(static holder => holder.Quantity > 0)
            .OrderBy(static holder => holder.PortfolioId)
            .ToList();
    }

    /// <summary>
    /// The titles an event may bring: those its items name and every stock or fund of the user's transactions.
    /// </summary>
    private async Task<Titles> ListTitles(List<EventFill> fills, CancellationToken token)
    {
        var owned = await dbContext.Assets
            .Where(asset => (asset.Kind == AssetKind.Stock || asset.Kind == AssetKind.Fund) && dbContext.Entries.Any(entry => entry.AssetId == asset.Id))
            .Select(static asset => new Trading212NewTitleItem { Value = AssetValue + asset.Id.ToString(), Symbol = asset.ShownSymbol ?? asset.Symbol })
            .ToListAsync(token);
        var named = new Dictionary<string, Trading212NewTitleItem>(StringComparer.Ordinal);

        foreach (var instrument in fills.Select(static fill => fill.Item.Order.Instrument).DistinctBy(static instrument => instrument.Ticker, StringComparer.Ordinal))
        {
            named[instrument.Ticker] = await this.FindAsset(instrument, token) is { } asset
                ? new Trading212NewTitleItem { Value = AssetValue + asset.Id, Symbol = asset.Symbol }
                : new Trading212NewTitleItem { Value = TickerValue + instrument.Ticker, Symbol = ShortTicker(instrument.Ticker) };
        }

        return new Titles(named, owned);
    }

    private async Task<TitleAsset?> FindAsset(Trading212Instrument instrument, CancellationToken token)
    {
        var currency = QuoteCurrency(instrument.Currency);

        return await dbContext.Assets
            .Where(asset => (asset.Kind == AssetKind.Stock || asset.Kind == AssetKind.Fund)
                && (asset.Symbol == instrument.Ticker || (asset.Isin == instrument.Isin && asset.QuoteAsset!.Symbol == currency)))
            .OrderByDescending(asset => asset.Symbol == instrument.Ticker)
            .ThenBy(static asset => asset.Created)
            .Select(static asset => new TitleAsset(asset.Id, asset.ShownSymbol ?? asset.Symbol))
            .FirstOrDefaultAsync(token);
    }

    /// <summary>
    /// The asset the value names, created from its item where no asset stands for it yet; none for an unknown value.
    /// </summary>
    private async Task<Guid?> ResolveTitle(string? value, List<EventFill> fills, CancellationToken token)
    {
        if (value?.StartsWith(AssetValue, StringComparison.Ordinal) == true && Guid.TryParse(value[AssetValue.Length..], CultureInfo.InvariantCulture, out var id))
        {
            var known = await dbContext.Assets.AnyAsync(asset => asset.Id == id && (asset.Kind == AssetKind.Stock || asset.Kind == AssetKind.Fund), token);

            return known ? id : null;
        }

        var instrument = fills.Select(static fill => fill.Item.Order.Instrument).FirstOrDefault(candidate => string.Equals(TickerValue + candidate.Ticker, value, StringComparison.Ordinal));

        if (instrument is null)
            return null;

        if (await this.FindAsset(instrument, token) is { } existing)
            return existing.Id;

        var currency = QuoteCurrency(instrument.Currency);
        var asset = new Asset
        {
            Kind = AssetKind.Stock,
            Symbol = instrument.Ticker,
            ShownSymbol = ShortTicker(instrument.Ticker),
            Isin = instrument.Isin,
            QuoteAssetId = (await CurrencyAssets.Resolve(dbContext, [currency], token)).Assets[currency].Id,
            PriceSource = PriceSource.Yahoo,
        };

        dbContext.Assets.Add(asset);

        return asset.Id;
    }

    /// <summary>
    /// The currency the account's cash moved in: that of the event's items, else the one the old title is priced in.
    /// </summary>
    private async Task<string> CashCurrency(List<EventFill> fills, Guid fromAssetId, CancellationToken token)
    {
        return fills.Count > 0
            ? fills[0].Item.Fill!.WalletImpact.Currency
            : await dbContext.Assets.Where(asset => asset.Id == fromAssetId).Select(static asset => asset.QuoteAsset!.Symbol).SingleAsync(token);
    }

    private async Task<Guid?> CashPortfolio(Guid accountId, CancellationToken token)
    {
        var name = options.Value.CashPortfolioName;

        return await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && portfolio.ExternalId == null)
            .OrderByDescending(portfolio => portfolio.Name == name)
            .ThenBy(static portfolio => portfolio.Name)
            .Select(static portfolio => (Guid?)portfolio.Id)
            .FirstOrDefaultAsync(token);
    }

    private static Trading212EventItem Item(AccountRow account, Guid? id, DateOnly day, List<EventFill> fills, List<EntryRow> entries, Titles titles, Trading212EventSave entry)
    {
        var held = entries
            .Where(row => row.Day < day && (id is null || row.EventId != id))
            .GroupBy(static row => (row.AssetId, row.Symbol))
            .Select(static group => new Trading212HeldTitleItem { AssetId = group.Key.AssetId, Symbol = group.Key.Symbol, Quantity = group.Sum(static row => row.Quantity) })
            .Where(title => title.Quantity > 0 || title.AssetId == entry.FromAssetId)
            .OrderBy(static title => title.Symbol, StringComparer.Ordinal)
            .ToList();
        var named = fills
            .Select(fill => titles.Named.GetValueOrDefault(fill.Item.Order.Instrument.Ticker))
            .OfType<Trading212NewTitleItem>();

        return new Trading212EventItem
        {
            Id = id,
            Day = day,
            AccountName = account.Name,
            CashCurrency = fills.Count > 0 ? fills[0].Item.Fill!.WalletImpact.Currency : "CZK",
            HeldTitles = held,
            NewTitles = named
                .Concat(titles.Owned.OrderBy(static title => title.Symbol, StringComparer.Ordinal))
                .DistinctBy(static title => title.Value, StringComparer.Ordinal)
                .ToList(),
            Entry = entry,
        };
    }

    private static Trading212EventSave Suggestion(EventGroup group, List<EntryRow> entries, Titles titles)
    {
        var received = group.Fills.FindAll(static fill => string.Equals(fill.Item.Order.Side, Buy, StringComparison.Ordinal));
        var given = group.Fills.Except(received).ToList();
        var from = given.Count > 0 && titles.Named[given[0].Item.Order.Instrument.Ticker].Value is var value && value.StartsWith(AssetValue, StringComparison.Ordinal)
            ? Guid.Parse(value[AssetValue.Length..], CultureInfo.InvariantCulture)
            : (Guid?)null;
        var held = Holders(entries, group.Day, from).Sum(static holder => holder.Quantity);
        var removed = given.Sum(static fill => Math.Abs(fill.Item.Fill!.Quantity));

        return new Trading212EventSave
        {
            SourceKeys = group.Fills.ConvertAll(static fill => fill.Key),
            Kind = group.Kind,
            FromAssetId = held > 0 ? from : null,
            ToTitle = received.Count > 0 ? titles.Named[received[0].Item.Order.Instrument.Ticker].Value : null,
            FromQuantity = removed > 0 ? removed : null,
            ToQuantity = received.Count > 0 ? received.Sum(static fill => Math.Abs(fill.Item.Fill!.Quantity)) : null,
            KeepsAcquisitionDay = true,
        };
    }

    private static Trading212EventSave Entered(CorporateEvent stored)
    {
        var merger = stored.Kind == CorporateEventKind.Merger;

        return new Trading212EventSave
        {
            SourceKeys = stored.SourceKeys,
            Kind = stored.Kind,
            FromAssetId = stored.FromAssetId,
            ToTitle = AssetValue + stored.ToAssetId,
            FromQuantity = merger ? stored.FromQuantity : null,
            ToQuantity = stored.ToQuantity,
            CostPercent = merger ? null : stored.CostShare * 100,
            Cash = stored.Cash,
            KeepsAcquisitionDay = stored.KeepsAcquisitionDay,
        };
    }

    private static string ShortTicker(string ticker)
    {
        return ticker.Split('_')[0];
    }

    private static string QuoteCurrency(string currency)
    {
        return string.Equals(currency, Pence, StringComparison.Ordinal) ? "GBP" : currency;
    }

    private sealed record AccountRow(Guid Id, string Name);

    private sealed record EventFill(string Key, Trading212OrderItem Item);

    private sealed record EventGroup(DateOnly Day, CorporateEventKind Kind, List<EventFill> Fills);

    private sealed record Target(AccountRow Account, DateOnly Day, IReadOnlyList<string> Keys);

    private sealed record EntryRow(Guid PortfolioId, Guid AssetId, string Symbol, DateOnly Day, decimal Quantity, Guid? EventId);

    private sealed record Holder(Guid PortfolioId, decimal Quantity);

    private sealed record TitleAsset(Guid Id, string Symbol);

    private sealed record Titles(Dictionary<string, Trading212NewTitleItem> Named, List<Trading212NewTitleItem> Owned);
}
