using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Trezor;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Investments;

internal sealed class InvestmentHistoryService(ApplicationDbContext dbContext, TimeProvider clock) : IInvestmentHistoryService
{
    public static readonly DateOnly FirstDay = new(2000, 1, 1);

    public async Task<InvestmentHistoryResult> GetInvestmentHistory(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        var byTags = tagIds is { Count: > 0 } || untagged;

        if (byTags && portfolioIds is { Count: > 0 })
            return InvestmentHistoryFailure.MixedSelection;

        var groups = byTags ? await this.ListTagGroups(tagIds ?? [], untagged, token) : [];
        var selection = byTags ? Union(groups) : await this.SelectPortfolios(portfolioIds, token);

        var portfolios = await this.ListSelectedPortfolios(selection, token);

        // A part a portfolio, then a part a tag group.
        List<IReadOnlySet<Guid>> parts =
        [
            .. portfolios.Select(static portfolio => new HashSet<Guid> { portfolio.Id }),
            .. groups.Select(static group => group.PortfolioIds.ToHashSet()),
        ];

        var inputs = await this.LoadInputs(lastDay, token);
        var calculated = InvestmentHistory.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, parts, from, lastDay);
        var history = calculated.Selected;
        var rows = await this.ListPortfolioRows(inputs, portfolios, calculated.Parts, token);

        var pricesAsOf = await dbContext.ImportRuns
            .Where(static run => run.Source <= DataSource.Yahoo && run.Outcome != ImportOutcome.Failed)
            .MaxAsync(static run => (DateTime?)run.Finished, token);

        return new InvestmentHistoryItem
        {
            Days = [.. history.Days.Select(DayItem)],
            Period = PeriodItem(history.Period),
            Total = PeriodItem(calculated.Total.Period),
            Portfolios = rows.Portfolios,
            Tags = [.. groups.Select((group, index) => TagRow(group, calculated.Parts[portfolios.Count + index], rows.Portfolios))],
            AssetsWithoutPrice =
            [
                .. rows.AssetsWithoutPrice
                    .OrderBy(static asset => asset.Symbol, StringComparer.Ordinal)
                    .ThenBy(static asset => asset.Portfolio, StringComparer.Ordinal),
            ],
            UnpairedTransfers = await this.ListUnpairedTransfers(history.UnpairedTransfers, history.TransferValues, token),
            ConfirmedTransfers = await this.ListConfirmedTransfers(selection, lastDay, history.TransferValues, token),
            PricesAsOf = pricesAsOf,
        };
    }

    private async Task<HashSet<Guid>> SelectPortfolios(IReadOnlyList<Guid>? portfolioIds, CancellationToken token)
    {
        return portfolioIds is { Count: > 0 }
            ? [.. portfolioIds]
            : await dbContext.Portfolios
                .Select(static portfolio => portfolio.Id)
                .ToHashSetAsync(token);
    }

    /// <summary>
    /// The known requested tags by name with their portfolios, then the portfolios without a tag when requested.
    /// </summary>
    private async Task<List<TagGroup>> ListTagGroups(IReadOnlyList<Guid> tagIds, bool untagged, CancellationToken token)
    {
        var groups = await dbContext.Tags
            .Where(tag => tagIds.Contains(tag.Id))
            .OrderBy(static tag => tag.Name)
            .Select(static tag => new TagGroup(
                tag.Id,
                tag.Name,
                tag.Portfolios
                    .OrderBy(static portfolioTag => portfolioTag.PortfolioId)
                    .Select(static portfolioTag => portfolioTag.PortfolioId)
                    .ToList()))
            .ToListAsync(token);

        if (!untagged)
            return groups;

        var portfolioIds = await dbContext.Portfolios
            .Where(portfolio => !dbContext.PortfolioTags.Any(portfolioTag => portfolioTag.PortfolioId == portfolio.Id))
            .Select(static portfolio => portfolio.Id)
            .ToListAsync(token);

        groups.Add(new TagGroup(TagId: null, Name: null, portfolioIds));

        return groups;
    }

    private static HashSet<Guid> Union(List<TagGroup> groups)
    {
        return [.. groups.SelectMany(static group => group.PortfolioIds)];
    }

    /// <summary>
    /// The tag's portfolios together: their state at the last day, their return from the selection's first day, and
    /// the oldest data day of the <paramref name="portfolios"/> rows among them.
    /// </summary>
    private static InvestmentTagItem TagRow(TagGroup group, History period, List<InvestmentPortfolioItem> portfolios)
    {
        var members = group.PortfolioIds.ToHashSet();
        var last = period.Days[^1];

        return new InvestmentTagItem
        {
            TagId = group.TagId,
            Name = group.Name,
            Value = Koruna(last.Value),
            Invested = Koruna(last.Invested),
            Profit = Koruna(last.Profit),
            TimeWeightedReturn = period.Period.TimeWeightedReturn,
            TimeWeightedReturnAnnual = period.Period.TimeWeightedReturnAnnual,
            DataAsOf = portfolios
                .Where(portfolio => members.Contains(portfolio.PortfolioId))
                .Min(static portfolio => portfolio.DataAsOf),
        };
    }

    private async Task<HistoryInputs> LoadInputs(DateOnly lastDay, CancellationToken token)
    {
        var assets = await dbContext.Assets
            .Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId, asset.Symbol))
            .ToListAsync(token);

        var prices = await dbContext.Prices
            .Where(price => price.Day <= lastDay)
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);

        // The ledger pairs a transfer before it cuts at the last day, so a pair's later side comes along.
        var transactions = await dbContext.Transactions
            .Where(transaction => transaction.Day <= lastDay
                || (transaction.TransferOutTransaction != null && transaction.TransferOutTransaction.Day <= lastDay)
                || dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id && other.Day <= lastDay))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new HistoryTransaction(
                transaction.Id,
                transaction.PortfolioId,
                transaction.Day,
                transaction.Kind,
                transaction.TransferOutTransactionId,
                transaction.Confirmed,
                transaction.Entries
                    .Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity))
                    .ToList()))
            .ToListAsync(token);

        return new HistoryInputs(assets, prices, transactions);
    }

    private async Task<List<SelectedPortfolio>> ListSelectedPortfolios(IReadOnlySet<Guid> selection, CancellationToken token)
    {
        return await dbContext.Portfolios
            .Where(portfolio => selection.Contains(portfolio.Id))
            .OrderBy(static portfolio => portfolio.Account!.Platform)
            .ThenBy(static portfolio => portfolio.Account!.Name)
            .ThenBy(static portfolio => portfolio.Name)
            .Select(static portfolio => new SelectedPortfolio(portfolio.Id, portfolio.Name, portfolio.AccountId, portfolio.Account!.Name, portfolio.Account.Platform))
            .ToListAsync(token);
    }

    /// <summary>
    /// A row a portfolio from its part of the history: its state at the last day, its return from the selection's first
    /// day, and what of it had no price.
    /// </summary>
    private async Task<PortfolioRows> ListPortfolioRows(HistoryInputs inputs, List<SelectedPortfolio> portfolios, IReadOnlyList<History> parts, CancellationToken token)
    {
        // A run that failed brought nothing; a deleted one has nothing left; AnyCoin brings no transaction of the wallet.
        var uploads = await dbContext.ImportRuns
            .Where(static run => run.AccountId != null && run.Outcome != ImportOutcome.Failed && run.Deleted == null && run.Source != DataSource.AnyCoin)
            .GroupBy(static run => run.AccountId!.Value)
            .Select(static group => new AccountUpload(group.Key, group.Max(static run => run.Finished)))
            .ToListAsync(token);

        var uploaded = uploads.ToDictionary(static upload => upload.AccountId, static upload => PragueCalendar.Day(new DateTimeOffset(upload.Finished, TimeSpan.Zero)));
        var symbols = inputs.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Symbol);
        var rows = new PortfolioRows([], []);

        foreach (var (portfolio, period) in portfolios.Zip(parts))
        {
            var last = period.Days[^1];

            rows.Portfolios.Add(new InvestmentPortfolioItem
            {
                PortfolioId = portfolio.Id,
                Name = portfolio.Name,
                Platform = portfolio.Platform,
                Account = portfolio.Account,
                Value = Koruna(last.Value),
                Invested = Koruna(last.Invested),
                Profit = Koruna(last.Profit),
                TimeWeightedReturn = period.Period.TimeWeightedReturn,
                TimeWeightedReturnAnnual = period.Period.TimeWeightedReturnAnnual,
                DataAsOf = this.DataAsOf(portfolio, uploaded),
            });

            rows.AssetsWithoutPrice.AddRange(period.AssetsWithoutPrice.Select(assetId => new AssetWithoutPriceItem { Symbol = symbols[assetId], Portfolio = portfolio.Name }));
        }

        return rows;
    }

    /// <summary>
    /// The day of the account's last upload; an account the user enters by hand is current.
    /// </summary>
    private DateOnly? DataAsOf(SelectedPortfolio portfolio, Dictionary<Guid, DateOnly> uploaded)
    {
        if (portfolio.Platform == Platform.Ibi)
            return PragueCalendar.Today(clock);

        return uploaded.TryGetValue(portfolio.AccountId, out var day) ? day : null;
    }

    private async Task<List<OpenTransferItem>> ListUnpairedTransfers(IReadOnlyList<Guid> transactionIds, IReadOnlyDictionary<Guid, decimal?> values, CancellationToken token)
    {
        // A transfer moves one asset.
        var transfers = await dbContext.Transactions
            .Where(transaction => transactionIds.Contains(transaction.Id))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new OpenTransfer(
                new OpenTransferItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    Portfolio = transaction.Portfolio!.Name,
                    Kind = transaction.Kind,
                    Symbol = transaction.Entries.Min(static entry => entry.Asset!.Symbol) ?? "",
                    Quantity = transaction.Entries.Sum(static entry => Math.Abs(entry.Quantity)),
                    Counterparty = transaction.Note,
                    ExchangeCandidates = Array.Empty<ExchangeCandidateItem>(),
                },
                transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain ? transaction.RawRecord.Content : null,
                transaction.Portfolio.AccountId,
                transaction.Entries.Count == 1 && transaction.Entries.All(static entry => entry.Asset!.Kind == AssetKind.Crypto)
                    ? transaction.Entries.Select(static entry => (Guid?)entry.AssetId).FirstOrDefault()
                    : null))
            .ToListAsync(token);

        // A candidate is reported itself, so dust is none.
        var candidates = (await this.ListExchangeCandidates(transfers, token))
            .FindAll(candidate => transactionIds.Contains(candidate.Item.TransactionId));

        // The note is the type of the row, which names the counterparty.
        return transfers.ConvertAll(transfer => Settled(transfer, candidates, values));
    }

    /// <summary>
    /// The open coin transfers in of the accounts the coin transfers out leave.
    /// </summary>
    private async Task<List<ExchangeCandidate>> ListExchangeCandidates(List<OpenTransfer> transfers, CancellationToken token)
    {
        var outs = transfers.Where(static transfer => transfer.Item.Kind == TransactionKind.TransferOut).ToList();

        if (outs.Count == 0)
            return [];

        var accountIds = outs.Select(static transfer => transfer.AccountId).ToHashSet();
        var firstDay = outs.Min(static transfer => transfer.Item.Day);
        var lastDay = outs.Max(static transfer => transfer.Item.Day).AddDays(1);

        return await dbContext.Transactions
            .Where(transaction => transaction.Kind == TransactionKind.TransferIn
                && transaction.TransferOutTransactionId == null
                && !transaction.Confirmed
                && accountIds.Contains(transaction.Portfolio!.AccountId)
                && transaction.Day >= firstDay
                && transaction.Day <= lastDay
                && transaction.Entries.Count == 1
                && transaction.Entries.All(static entry => entry.Asset!.Kind == AssetKind.Crypto))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new ExchangeCandidate(
                new ExchangeCandidateItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    Portfolio = transaction.Portfolio!.Name,
                    Symbol = transaction.Entries.Single().Asset!.Symbol,
                },
                transaction.Portfolio.AccountId,
                transaction.Entries.Single().AssetId))
            .ToListAsync(token);
    }

    private static OpenTransferItem Settled(OpenTransfer transfer, List<ExchangeCandidate> candidates, IReadOnlyDictionary<Guid, decimal?> values)
    {
        return transfer.Item with
        {
            Value = TransferValue(values, transfer.Item.TransactionId),
            ExplorerUrl = ExplorerUrl(transfer.Item.Symbol, transfer.TrezorContent),
            Counterparty = PortuCsv.CounterpartyOrDefault(transfer.Item.Counterparty ?? ""),
            ExchangeCandidates = ExchangeCandidates(transfer, candidates),
        };
    }

    private static List<ExchangeCandidateItem> ExchangeCandidates(OpenTransfer transfer, List<ExchangeCandidate> candidates)
    {
        if (transfer.Item.Kind != TransactionKind.TransferOut || transfer.AssetId is not { } assetId)
            return [];

        var given = new CryptoTransfer(transfer.Item.TransactionId, TransactionKind.TransferOut, transfer.Item.Day, transfer.AccountId, assetId, Quantity: 0, TransactionId: null);

        return
        [
            .. candidates
                .Where(candidate => CryptoExchanges.Fits(given, new CryptoTransfer(candidate.Item.TransactionId, TransactionKind.TransferIn, candidate.Item.Day, candidate.AccountId, candidate.AssetId, Quantity: 0, TransactionId: null)))
                .Select(static candidate => candidate.Item),
        ];
    }

    private async Task<List<ConfirmedTransferItem>> ListConfirmedTransfers(
        IReadOnlySet<Guid> selection,
        DateOnly lastDay,
        IReadOnlyDictionary<Guid, decimal?> values,
        CancellationToken token)
    {
        // An exchange shows by its transfer out; a transfer in of one names the coin it was given for.
        var transfers = await dbContext.Transactions
            .Where(transaction => transaction.Confirmed
                && transaction.Day <= lastDay
                && selection.Contains(transaction.PortfolioId)
                && (transaction.TransferOutTransactionId == null || !selection.Contains(transaction.TransferOutTransaction!.PortfolioId)))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(transaction => new ConfirmedTransfer(
                new ConfirmedTransferItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    Portfolio = transaction.Portfolio!.Name,
                    Kind = transaction.Kind,
                    Symbol = transaction.Entries.Min(static entry => entry.Asset!.Symbol) ?? "",
                    Quantity = transaction.Entries.Sum(static entry => Math.Abs(entry.Quantity)),
                    ExchangedFor = transaction.Kind == TransactionKind.TransferIn
                        ? transaction.TransferOutTransaction!.Entries.Min(static entry => entry.Asset!.Symbol)
                        : dbContext.Transactions
                            .Where(other => other.TransferOutTransactionId == transaction.Id)
                            .SelectMany(static other => other.Entries)
                            .Min(static entry => entry.Asset!.Symbol),
                },
                transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain ? transaction.RawRecord.Content : null))
            .ToListAsync(token);

        return transfers.ConvertAll(transfer => Detailed(transfer, values));
    }

    private static ConfirmedTransferItem Detailed(ConfirmedTransfer transfer, IReadOnlyDictionary<Guid, decimal?> values)
    {
        return transfer.Item with
        {
            Value = transfer.Item.ExchangedFor is null ? TransferValue(values, transfer.Item.TransactionId) : null,
            ExplorerUrl = ExplorerUrl(transfer.Item.Symbol, transfer.TrezorContent),
        };
    }

    private static decimal? TransferValue(IReadOnlyDictionary<Guid, decimal?> values, Guid transactionId)
    {
        return values.GetValueOrDefault(transactionId) is { } value ? Koruna(Math.Abs(value)) : null;
    }

    private static string? ExplorerUrl(string symbol, string? trezorContent)
    {
        return CryptoTransferPairing.TransactionId(trezorContent) is { } transactionId
            ? BlockExplorer.TransactionUrl(symbol, transactionId)?.AbsoluteUri
            : null;
    }

    private static InvestmentHistoryFailure? RangeFailure(DateOnly? from, DateOnly lastDay, DateOnly today)
    {
        if (from < FirstDay)
            return InvestmentHistoryFailure.FromOutOfRange;

        if (lastDay < FirstDay || lastDay > today)
            return InvestmentHistoryFailure.ToOutOfRange;

        return from > lastDay ? InvestmentHistoryFailure.FromAfterTo : null;
    }

    private static InvestmentDayItem DayItem(HistoryDay day)
    {
        return new InvestmentDayItem
        {
            Day = day.Day,
            Value = Koruna(day.Value),
            Deposits = Koruna(day.Deposits),
            Withdrawals = Koruna(day.Withdrawals),
            Invested = Koruna(day.Invested),
            Profit = Koruna(day.Profit),
        };
    }

    private static InvestmentPeriodItem PeriodItem(HistoryPeriod period)
    {
        return new InvestmentPeriodItem
        {
            From = period.From,
            To = period.To,
            Deposits = Koruna(period.Deposits),
            Withdrawals = Koruna(period.Withdrawals),
            Profit = Koruna(period.Profit),
            TimeWeightedReturn = period.TimeWeightedReturn,
            TimeWeightedReturnAnnual = period.TimeWeightedReturnAnnual,
            MoneyWeightedReturn = period.MoneyWeightedReturn,
            MoneyWeightedReturnAnnual = period.MoneyWeightedReturnAnnual,
        };
    }

    private static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    private sealed record HistoryInputs(IReadOnlyList<HistoryAsset> Assets, IReadOnlyList<HistoryPrice> Prices, IReadOnlyList<HistoryTransaction> Transactions);

    private sealed record TagGroup(Guid? TagId, string? Name, List<Guid> PortfolioIds);

    private sealed record PortfolioRows(List<InvestmentPortfolioItem> Portfolios, List<AssetWithoutPriceItem> AssetsWithoutPrice);

    private sealed record SelectedPortfolio(Guid Id, string Name, Guid AccountId, string Account, Platform Platform);

    private sealed record AccountUpload(Guid AccountId, DateTime Finished);

    /// <summary>
    /// <c>TrezorContent</c> is the row of a Trezor export or the record of a chain transaction; <c>AssetId</c> is the coin of a coin transfer.
    /// </summary>
    private sealed record OpenTransfer(OpenTransferItem Item, string? TrezorContent, Guid AccountId, Guid? AssetId);

    private sealed record ConfirmedTransfer(ConfirmedTransferItem Item, string? TrezorContent);

    private sealed record ExchangeCandidate(ExchangeCandidateItem Item, Guid AccountId, Guid AssetId);
}
