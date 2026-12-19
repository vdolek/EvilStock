using EvilBrains.EvilStock.Api.Contract.Incomes;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Incomes;

internal sealed class IncomeService(ApplicationDbContext dbContext, TimeProvider clock) : IIncomeService
{
    public async Task<IncomeResult> GetIncome(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (InvestmentSelection.RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        if (InvestmentSelection.IsMixed(portfolioIds, tagIds, untagged, allTags))
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, _) = await InvestmentSelection.Resolve(dbContext, portfolioIds, tagIds, untagged, allTags, token);
        var portfolios = await dbContext.Portfolios
            .Where(portfolio => selection.Contains(portfolio.Id))
            .OrderBy(static portfolio => portfolio.Account!.Platform)
            .ThenBy(static portfolio => portfolio.Account!.Name)
            .ThenBy(static portfolio => portfolio.Name)
            .Select(static portfolio => new IncomePortfolioItem
            {
                PortfolioId = portfolio.Id,
                Name = portfolio.Name,
                Platform = portfolio.Account!.Platform,
                Account = portfolio.Account.Name,
            })
            .ToListAsync(token);
        var inputs = await HistoryInputs.Load(dbContext, lastDay, token);

        using var span = Spans.Source.StartActivity("Calculate income");

        span?.SetTag("portfolios", selection.Count);

        var income = Income.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, from, lastDay, today);

        span?.SetTag("rows", income.Rows.Count);

        return Item(income, portfolios);
    }

    private static IncomeItem Item(IncomeSet income, List<IncomePortfolioItem> portfolios)
    {
        return new IncomeItem
        {
            From = income.From,
            To = income.To,
            FirstDay = income.FirstDay,
            Net = Koruna.Round(income.Net),
            WithheldTax = Koruna.Round(income.WithheldTax),
            MonthCount = income.MonthCount,
            MonthlyAverage = Koruna.Round(income.MonthlyAverage),
            LastYear = Koruna.Round(income.LastYear),
            YearChange = income.YearChange,
            Yield = income.Yield,
            Forecast = Koruna.Round(income.Forecast),
            Months = income.Months
                .Select(static month => new IncomeMonthItem
                {
                    From = month.From,
                    To = month.To,
                    Forecast = month.Forecast,
                    Dividends = Koruna.Round(month.Dividends),
                    Interest = Koruna.Round(month.Interest),
                    Staking = Koruna.Round(month.Staking),
                    WithheldTax = Koruna.Round(month.WithheldTax),
                    Average = Koruna.Round(month.Average),
                })
                .ToArray(),
            Rows = income.Rows
                .Select(row => new IncomeRowItem
                {
                    Key = row.Key,
                    Kind = row.Kind,
                    AssetKey = row.AssetKey,
                    AssetKind = row.Asset?.Kind,
                    Name = row.Asset is { } asset ? AssetNames.Display(asset.Kind, asset.Symbol, asset.Name) : null,
                    Symbol = row.Asset?.Symbol,
                    Portfolios = portfolios.FindAll(portfolio => row.PortfolioIds.Contains(portfolio.PortfolioId)),
                    Payouts = row.Payouts,
                    WithheldTax = Koruna.Round(row.WithheldTax),
                    Net = Koruna.Round(row.Net),
                    LastDay = row.LastDay,
                    YieldOnCost = row.YieldOnCost,
                    Forecast = Koruna.Round(row.Forecast),
                })
                .ToArray(),
            RewardsWithoutPrice = income.RewardsWithoutPrice,
        };
    }
}
