using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Investments;

internal sealed class InvestmentHistoryService(ApplicationDbContext dbContext, TimeProvider clock) : IInvestmentHistoryService
{
    public async Task<InvestmentHistoryResult> GetInvestmentHistory(
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (InvestmentSelection.RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        if (selectionQuery.IsMixed)
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, groups) = await InvestmentSelection.Resolve(dbContext, selectionQuery, token);

        var portfolios = await this.ListSelectedPortfolios(selection, token);

        // A part a portfolio, then a part a tag group.
        List<IReadOnlySet<Guid>> parts =
        [
            .. portfolios.Select(static portfolio => new HashSet<Guid> { portfolio.Id }),
            .. groups.Select(static group => group.PortfolioIds.ToHashSet()),
        ];

        var inputs = await HistoryInputs.Load(dbContext, lastDay, token);
        var calculated = Calculate(inputs, selection, parts, from, lastDay);
        var history = calculated.Selected;
        var rows = await this.ListPortfolioRows(inputs, portfolios, calculated.Parts, token);
        var pricesAsOf = await this.PricesAsOf(token);
        var flows = await this.ListFlows(history, token);
        var jumps = await this.PriceJumps(inputs, history, lastDay, token);

        return new InvestmentHistoryItem
        {
            Days = history.Days.Select(DayItem).ToArray(),
            Period = PeriodItem(history.Period),
            Total = PeriodItem(calculated.Total.Period),
            Portfolios = rows.Portfolios,
            Tags = groups.Select((group, index) => TagRow(group, calculated.Parts[portfolios.Count + index], rows.Portfolios)).ToArray(),
            AssetsWithoutPrice = rows.AssetsWithoutPrice
                .OrderBy(static asset => asset.Symbol, StringComparer.Ordinal)
                .ThenBy(static asset => asset.Portfolio, StringComparer.Ordinal)
                .ToArray(),
            StalePrices = StalePrices(inputs, history, lastDay),
            PriceJumps = jumps,
            Inflows = flows.Inflows,
            Outflows = flows.Outflows,
            UnpairedTransfers = history.UnpairedTransfers.Count,
            PricesAsOf = pricesAsOf,
        };
    }

    private static HistorySet Calculate(HistoryInputs inputs, HashSet<Guid> selection, List<IReadOnlySet<Guid>> parts, DateOnly? from, DateOnly lastDay)
    {
        using var span = Spans.Source.StartActivity("Calculate history");

        span?.SetTag("portfolios", selection.Count);
        span?.SetTag("parts", parts.Count);

        return InvestmentHistory.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, parts, from, lastDay);
    }

    private static StalePriceItem[] StalePrices(HistoryInputs inputs, History history, DateOnly lastDay)
    {
        var assets = inputs.Assets.ToDictionary(static asset => asset.Id);

        // Rows of one stock from different sources warn once, from the oldest price.
        return PriceWarnings.Stale(history.HeldAtEnd, inputs.Prices, lastDay)
            .GroupBy(stale => assets[stale.AssetId].ShownSymbol, StringComparer.Ordinal)
            .Select(static group => new StalePriceItem { Symbol = group.Key, Day = group.Min(static stale => stale.Day) })
            .OrderBy(static stale => stale.Symbol, StringComparer.Ordinal)
            .ToArray();
    }

    private async Task<PriceJumpItem[]> PriceJumps(HistoryInputs inputs, History history, DateOnly lastDay, CancellationToken token)
    {
        var held = history.HeldAtEnd;
        var splits = await dbContext.Splits
            .Where(split => held.Contains(split.AssetId) && split.Day <= lastDay)
            .Select(static split => new AssetSplit(split.AssetId, split.Day, split.Ratio))
            .ToListAsync(token);
        var assets = inputs.Assets.ToDictionary(static asset => asset.Id);

        // Rows of one stock from different sources warn once.
        return PriceWarnings.Jumps(held, inputs.Prices, splits, lastDay)
            .GroupBy(jump => AssetKey.Of(assets[jump.AssetId]), StringComparer.Ordinal)
            .Select(static group => new { group.Key, Jump = group.MaxBy(static jump => jump.Day)! })
            .Select(pair => new PriceJumpItem { Symbol = assets[pair.Jump.AssetId].ShownSymbol, AssetKey = pair.Key, Factor = decimal.Round(pair.Jump.Factor, 1, MidpointRounding.ToEven) })
            .OrderBy(static jump => jump.Symbol, StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// When the last download of asset prices or exchange rates that did not fail finished.
    /// </summary>
    private async Task<DateTime?> PricesAsOf(CancellationToken token)
    {
        return await dbContext.ImportRuns
            .Where(static run => (run.Source == DataSource.Cnb || run.Source == DataSource.Yahoo) && run.Outcome != ImportOutcome.Failed)
            .MaxAsync(static run => (DateTime?)run.Finished, token);
    }


    /// <summary>
    /// The inflows and the outflows by day with the names of their portfolios and accounts.
    /// </summary>
    private async Task<FlowItems> ListFlows(History history, CancellationToken token)
    {
        if (history.Inflows.Count == 0 && history.Outflows.Count == 0)
            return new FlowItems([], []);

        HashSet<Guid> ids =
        [
            .. history.Inflows.Select(static inflow => inflow.PortfolioId),
            .. history.Inflows.Select(static inflow => inflow.SourcePortfolioId).OfType<Guid>(),
            .. history.Outflows.Select(static outflow => outflow.PortfolioId),
            .. history.Outflows.Select(static outflow => outflow.TargetPortfolioId).OfType<Guid>(),
        ];

        var names = await dbContext.Portfolios
            .Where(portfolio => ids.Contains(portfolio.Id))
            .Select(static portfolio => new PortfolioName(portfolio.Id, portfolio.Name, portfolio.Account!.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Id, token);

        return new FlowItems(
            history.Inflows
                .OrderBy(static inflow => inflow.Day)
                .Select(inflow => new InvestmentInflowItem
                {
                    Day = inflow.Day,
                    Portfolio = names[inflow.PortfolioId].Name,
                    Account = names[inflow.PortfolioId].Account,
                    SourcePortfolioId = inflow.SourcePortfolioId,
                    SourcePortfolio = inflow.SourcePortfolioId is { } source ? names[source].Name : null,
                    SourceAccount = inflow.SourcePortfolioId is { } sourceAccount ? names[sourceAccount].Account : null,
                    Amount = Koruna.Round(inflow.Amount),
                })
                .ToList(),
            history.Outflows
                .OrderBy(static outflow => outflow.Day)
                .Select(outflow => new InvestmentOutflowItem
                {
                    Day = outflow.Day,
                    PortfolioId = outflow.PortfolioId,
                    Portfolio = names[outflow.PortfolioId].Name,
                    Account = names[outflow.PortfolioId].Account,
                    TargetPortfolioId = outflow.TargetPortfolioId,
                    TargetPortfolio = outflow.TargetPortfolioId is { } target ? names[target].Name : null,
                    TargetAccount = outflow.TargetPortfolioId is { } targetAccount ? names[targetAccount].Account : null,
                    Amount = Koruna.Round(outflow.Amount),
                })
                .ToList());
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
            Value = Koruna.Round(last.Value),
            Invested = Koruna.Round(last.Invested),
            Profit = Koruna.Round(last.Profit),
            TimeWeightedReturn = period.Period.TimeWeightedReturn,
            TimeWeightedReturnAnnual = period.Period.TimeWeightedReturnAnnual,
            DataAsOf = portfolios
                .Where(portfolio => members.Contains(portfolio.PortfolioId))
                .Min(static portfolio => portfolio.DataAsOf),
        };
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
        using var span = Spans.Source.StartActivity("List portfolio rows");

        var uploaded = await AccountDataDays.ListByAccount(dbContext, token);
        var symbols = inputs.Assets.ToDictionary(static asset => asset.Id, static asset => asset.ShownSymbol);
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
                Value = Koruna.Round(last.Value),
                Invested = Koruna.Round(last.Invested),
                Profit = Koruna.Round(last.Profit),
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
        if (portfolio.Platform == Platform.EmployeeShares)
            return PragueCalendar.Today(clock);

        return uploaded.TryGetValue(portfolio.AccountId, out var day) ? day : null;
    }

    private static InvestmentDayItem DayItem(HistoryDay day)
    {
        return new InvestmentDayItem
        {
            Day = day.Day,
            Value = Koruna.Round(day.Value),
            Deposits = Koruna.Round(day.Deposits),
            Withdrawals = Koruna.Round(day.Withdrawals),
            Invested = Koruna.Round(day.Invested),
            Profit = Koruna.Round(day.Profit),
            Outflows = Koruna.Round(day.Outflows),
            InvestedOutflows = Koruna.Round(day.InvestedOutflows),
            PeriodProfit = Koruna.Round(day.PeriodProfit),
            TimeWeightedReturn = day.TimeWeightedReturn,
        };
    }

    internal static InvestmentPeriodItem PeriodItem(HistoryPeriod period)
    {
        return new InvestmentPeriodItem
        {
            From = period.From,
            To = period.To,
            Deposits = Koruna.Round(period.Deposits),
            Withdrawals = Koruna.Round(period.Withdrawals),
            Profit = Koruna.Round(period.Profit),
            TimeWeightedReturn = period.TimeWeightedReturn,
            TimeWeightedReturnAnnual = period.TimeWeightedReturnAnnual,
            MoneyWeightedReturn = period.MoneyWeightedReturn,
            MoneyWeightedReturnAnnual = period.MoneyWeightedReturnAnnual,
        };
    }

    private sealed record PortfolioRows(List<InvestmentPortfolioItem> Portfolios, List<AssetWithoutPriceItem> AssetsWithoutPrice);

    private sealed record PortfolioName(Guid Id, string Name, string Account);

    private sealed record FlowItems(List<InvestmentInflowItem> Inflows, List<InvestmentOutflowItem> Outflows);

    private sealed record SelectedPortfolio(Guid Id, string Name, Guid AccountId, string Account, Platform Platform);
}
