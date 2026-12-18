using System.Text;
using EvilBrains.EvilStock.Api.Contract.Transactions;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Transactions;

internal sealed class TransactionListService(ApplicationDbContext dbContext, TimeProvider clock) : ITransactionListService
{
    public async Task<TransactionListResult> GetTransactions(TransactionListQuery query, CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = query.To ?? today;

        if (InvestmentSelection.RangeFailure(query.From, lastDay, today) is { } failure)
            return failure;

        if ((query.TagIds is { Count: > 0 } || query.Untagged) && query.PortfolioIds is { Count: > 0 })
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, _) = await InvestmentSelection.Resolve(dbContext, query.PortfolioIds, query.TagIds, query.Untagged, token);
        var inputs = await HistoryInputs.Load(dbContext, lastDay, token);
        var rows = Calculate(inputs, selection, query.From, lastDay);

        if (query.GroupByDay)
            rows = TransactionJournal.GroupByDay(rows);

        var portfolios = await dbContext.Portfolios
            .Select(static portfolio => new PortfolioName(portfolio.Id, portfolio.Name, portfolio.Account!.Platform, portfolio.Account.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Id, token);
        var assets = inputs.Assets.ToDictionary(static asset => asset.Id, AssetItem);
        var items = rows.Select(row => (Row: row, Item: Item(row, portfolios, assets))).ToList();

        var narrowed = items.FindAll(item => Matches(item.Item, query.AssetKey, query.Search));
        var filtered = query.Groups is { Count: > 0 } groups ? narrowed.FindAll(item => groups.Contains(item.Item.Group)) : narrowed;
        var page = filtered.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).Select(static item => item.Item).ToList();
        var contents = await this.ChainContents(page, token);

        return new TransactionListItem
        {
            From = query.From ?? (rows.Count > 0 ? rows[^1].Day : lastDay),
            To = lastDay,
            Summary = SummaryItem(TransactionJournal.Summarize(narrowed.Select(static item => item.Row))),
            Groups =
            [
                .. Enum.GetValues<JournalGroup>().Select(group => new TransactionGroupItem { Group = group, Count = narrowed.Count(item => item.Item.Group == group) }),
            ],
            Months =
            [
                .. filtered
                    .GroupBy(static item => new DateOnly(item.Row.Day.Year, item.Row.Day.Month, 1))
                    .Select(static month => MonthItem(month.Key, TransactionJournal.Summarize(month.Select(static item => item.Row)))),
            ],
            Total = filtered.Count,
            Items = page.ConvertAll(item => item with { ExplorerUrl = ExplorerUrl(item, contents) }),
            Assets =
            [
                .. items
                    .SelectMany(static item => new[] { item.Item.Asset, item.Item.GivenAsset })
                    .OfType<TransactionAssetItem>()
                    .DistinctBy(static asset => asset.Key, StringComparer.Ordinal)
                    .OrderBy(static asset => asset.Name, StringComparer.CurrentCulture),
            ],
        };
    }

    /// <summary>
    /// The records of the transactions of the rows that a Trezor export or a chain download brought, with the coin of
    /// each, by transaction.
    /// </summary>
    private async Task<Dictionary<Guid, ChainRecord>> ChainContents(List<TransactionItem> items, CancellationToken token)
    {
        var ids = items.Where(static item => item.Asset?.Kind == AssetKind.Crypto || item.GivenAsset?.Kind == AssetKind.Crypto).SelectMany(static item => item.TransactionIds).ToList();

        if (ids.Count == 0)
            return [];

        return await dbContext.Transactions
            .Where(transaction => ids.Contains(transaction.Id)
                && (transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain))
            .Select(static transaction => new
            {
                transaction.Id,
                Record = new ChainRecord(
                    transaction.RawRecord!.Content,
                    transaction.Entries.Where(static entry => entry.Asset!.Kind == AssetKind.Crypto).Select(static entry => entry.Asset!.Symbol).FirstOrDefault()),
            })
            .ToDictionaryAsync(static row => row.Id, static row => row.Record, token);
    }

    /// <summary>
    /// The explorer page of the row, where its transactions name one blockchain transaction.
    /// </summary>
    private static string? ExplorerUrl(TransactionItem item, Dictionary<Guid, ChainRecord> contents)
    {
        var urls = item.TransactionIds
            .Select(id => contents.GetValueOrDefault(id) is { Symbol: { } symbol } record ? ExplorerLinks.TransactionUrl(symbol, record.Content) : null)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)
            .ToList();

        return urls.Count == 1 ? urls[0] : null;
    }

    private static IReadOnlyList<JournalRow> Calculate(HistoryInputs inputs, HashSet<Guid> selection, DateOnly? from, DateOnly lastDay)
    {
        using var span = Spans.Source.StartActivity("Calculate transaction journal");

        span?.SetTag("portfolios", selection.Count);

        return TransactionJournal.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, from, lastDay);
    }

    private static TransactionAssetItem AssetItem(HistoryAsset asset)
    {
        return new TransactionAssetItem
        {
            Key = AssetKey.Of(asset),
            Name = AssetNames.Display(asset.Kind, asset.Symbol, asset.Name),
            Symbol = asset.Symbol,
            Kind = asset.Kind,
        };
    }

    private static TransactionItem Item(JournalRow row, Dictionary<Guid, PortfolioName> portfolios, Dictionary<Guid, TransactionAssetItem> assets)
    {
        var portfolio = portfolios[row.PortfolioId];
        var other = row.OtherPortfolioId is { } otherId ? portfolios[otherId] : null;
        var pieces = row.Quantity is > 0 ? row.Quantity : null;
        var currency = row.CurrencyId is { } currencyId ? assets[currencyId] : null;

        return new TransactionItem
        {
            TransactionIds = row.TransactionIds,
            Day = row.Day,
            Kind = row.Kind,
            Group = TransactionJournal.GroupOf(row.Kind),
            PortfolioId = row.PortfolioId,
            Portfolio = portfolio.Name,
            Account = portfolio.Account,
            Platform = portfolio.Platform,
            OtherPortfolioId = row.OtherPortfolioId,
            OtherPortfolio = other?.Name,
            OtherAccount = other?.Account,
            Asset = row.AssetId is { } assetId ? assets[assetId] : null,
            Quantity = row.Quantity,
            GivenAsset = row.GivenAssetId is { } givenId ? assets[givenId] : null,
            GivenQuantity = row.GivenQuantity,
            Price = pieces is { } count && row.Amount != 0 ? Math.Abs(row.Amount) / count : null,
            Amount = Koruna(row.Amount),
            Currency = currency?.Symbol,
            CurrencyAmount = row.CurrencyAmount,
            CurrencyPrice = pieces is { } piecesBought && row.CurrencyAmount is { } paid and not 0 ? Math.Abs(paid) / piecesBought : null,
            Fee = row.Fee,
            Realized = row.Realized != 0 ? Koruna(row.Realized) : null,
            Note = row.Note,
        };
    }

    /// <summary>
    /// Whether the row is of the asset and holds the search in a symbol or name of its assets, a name of its portfolios
    /// or accounts, its platform or its note, regardless of case and diacritics.
    /// </summary>
    private static bool Matches(TransactionItem item, string? assetKey, string? search)
    {
        if (assetKey is not null && !string.Equals(item.Asset?.Key, assetKey, StringComparison.Ordinal) && !string.Equals(item.GivenAsset?.Key, assetKey, StringComparison.Ordinal))
            return false;

        if (string.IsNullOrWhiteSpace(search))
            return true;

        var needle = Folded(search.Trim());
        string?[] texts =
        [
            item.Asset?.Symbol, item.Asset?.Name, item.GivenAsset?.Symbol, item.GivenAsset?.Name, item.Portfolio, item.Account,
            item.OtherPortfolio, item.OtherAccount, item.Platform.ToString(), item.Note,
        ];

        return texts.Any(text => text is not null && Folded(text).Contains(needle, StringComparison.Ordinal));
    }

    /// <summary>
    /// The text in lower case without diacritics.
    /// </summary>
    private static string Folded(string text)
    {
        var builder = new StringBuilder(text.Length);

        foreach (var character in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    private static TransactionSummaryItem SummaryItem(JournalSummary summary)
    {
        return new TransactionSummaryItem
        {
            Bought = Koruna(summary.Bought),
            Buys = summary.Buys,
            Sold = Koruna(summary.Sold),
            Sales = summary.Sales,
            Realized = Koruna(summary.Realized),
            Deposits = Koruna(summary.Deposits),
            Withdrawals = Koruna(summary.Withdrawals),
            Income = Koruna(summary.Income),
            Fees = Koruna(summary.Fees),
        };
    }

    private static TransactionMonthItem MonthItem(DateOnly month, JournalSummary summary)
    {
        return new TransactionMonthItem
        {
            Month = month,
            Count = summary.Count,
            Bought = Koruna(summary.Bought),
            Sold = Koruna(summary.Sold),
            Deposits = Koruna(summary.Deposits),
            Withdrawals = Koruna(summary.Withdrawals),
        };
    }

    private static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    private sealed record ChainRecord(string Content, string? Symbol);

    private sealed record PortfolioName(Guid Id, string Name, Platform Platform, string Account);
}
