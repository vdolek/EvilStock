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
        DateOnly? from,
        DateOnly? to,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (InvestmentSelection.RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        if ((tagIds is { Count: > 0 } || untagged) && portfolioIds is { Count: > 0 })
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, _) = await InvestmentSelection.Resolve(dbContext, portfolioIds, tagIds, untagged, token);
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
            Net = Koruna(income.Net),
            WithheldTax = Koruna(income.WithheldTax),
            MonthCount = income.MonthCount,
            MonthlyAverage = Koruna(income.MonthlyAverage),
            LastYear = Koruna(income.LastYear),
            YearChange = income.YearChange,
            Yield = income.Yield,
            Forecast = Koruna(income.Forecast),
            Months = income.Months
                .Select(static month => new IncomeMonthItem
                {
                    From = month.From,
                    To = month.To,
                    Forecast = month.Forecast,
                    Dividends = Koruna(month.Dividends),
                    Interest = Koruna(month.Interest),
                    Staking = Koruna(month.Staking),
                    WithheldTax = Koruna(month.WithheldTax),
                    Average = Koruna(month.Average),
                })
                .ToArray(),
            Rows = income.Rows
                .Select(row => new IncomeRowItem
                {
                    Key = row.Key,
                    Kind = row.Kind,
                    AssetKey = row.AssetKey,
                    AssetKind = row.Asset?.Kind,
                    Name = row.Asset is { } asset ? AssetNames.Display(asset.Kind, asset.ShownSymbol, asset.Name) : null,
                    Symbol = row.Asset?.ShownSymbol,
                    Portfolios = portfolios.FindAll(portfolio => row.PortfolioIds.Contains(portfolio.PortfolioId)),
                    Payouts = row.Payouts,
                    WithheldTax = Koruna(row.WithheldTax),
                    Net = Koruna(row.Net),
                    LastDay = row.LastDay,
                    YieldOnCost = row.YieldOnCost,
                    Forecast = Koruna(row.Forecast),
                })
                .ToArray(),
            RewardsWithoutPrice = income.RewardsWithoutPrice,
        };
    }

    private static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal? Koruna(decimal? amount)
    {
        return amount is { } value ? Koruna(value) : null;
    }
}
