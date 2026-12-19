using EvilBrains.EvilStock.Api.Contract.Projections;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Business.Projections;

internal sealed class ProjectionService(ApplicationDbContext dbContext, TimeProvider clock) : IProjectionService
{
    public const int MaxYears = 30;

    public async Task<ProjectionResult> GetProjection(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly to,
        DepositMode deposits,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);

        if (InvestmentSelection.RangeFailure(from, today, today) is not null)
            return ProjectionFailure.FromOutOfRange;

        if (to <= today)
            return ProjectionFailure.ToNotInFuture;

        if (to > today.AddYears(MaxYears))
            return ProjectionFailure.ToTooFar;

        if (InvestmentSelection.IsMixed(portfolioIds, tagIds, untagged, allTags))
            return ProjectionFailure.MixedSelection;

        var selection = await InvestmentSelection.Resolve(dbContext, portfolioIds, tagIds, untagged, allTags, token);
        var inputs = await HistoryInputs.Load(dbContext, today, token);
        var history = Calculate(inputs, selection.PortfolioIds, from, today);
        var basis = ProjectionBasis.Calculate(history);
        var last = history.Days[^1];
        var months = basis is null ? [] : Simulate(basis, last, ProjectionSteps.Between(today, to), deposits);

        return new ProjectionItem
        {
            History = history.Days
                .Where(day => day.Day.AddDays(1).Day == 1 || day == last)
                .Select(static day => new ProjectionHistoryItem { Day = day.Day, Value = Koruna.Round(day.Value), Invested = Koruna.Round(day.Invested) })
                .ToArray(),
            Months = months.Select(MonthItem).ToArray(),
            Basis = basis is null ? null : BasisItem(basis),
        };
    }

    /// <summary>
    /// The history of the selection to today, from <paramref name="from"/> when it is after the first transaction.
    /// </summary>
    private static History Calculate(HistoryInputs inputs, HashSet<Guid> selection, DateOnly? from, DateOnly today)
    {
        using var span = Spans.Source.StartActivity("Calculate history");

        span?.SetTag("portfolios", selection.Count);

        var calculated = InvestmentHistory.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, [], from, today);

        return from > calculated.Total.Period.From ? calculated.Selected : calculated.Total;
    }

    private static IReadOnlyList<ProjectedMonth> Simulate(ProjectionBasis basis, HistoryDay today, IReadOnlyList<ProjectionStep> steps, DepositMode deposits)
    {
        using var span = Spans.Source.StartActivity("Simulate projection");

        span?.SetTag("paths", Projection.Paths);
        span?.SetTag("steps", steps.Count);

        return Projection.Simulate(basis, today.Value, today.Invested, steps, deposits);
    }

    private static ProjectionMonthItem MonthItem(ProjectedMonth month)
    {
        return new ProjectionMonthItem
        {
            Day = month.Day,
            Deposit = Koruna.Round(month.Deposit),
            Invested = Koruna.Round(month.Invested),
            Pessimistic = ScenarioItem(month.Pessimistic),
            Realistic = ScenarioItem(month.Realistic),
            Optimistic = ScenarioItem(month.Optimistic),
            LossProbability = month.LossProbability,
        };
    }

    private static ProjectionScenarioItem ScenarioItem(ProjectedScenario scenario)
    {
        return new ProjectionScenarioItem { Value = Koruna.Round(scenario.Value), Profit = Koruna.Round(scenario.Profit) };
    }

    private static ProjectionBasisItem BasisItem(ProjectionBasis basis)
    {
        return new ProjectionBasisItem
        {
            From = basis.From,
            To = basis.To,
            Months = basis.Months,
            ShortHistory = basis.ShortHistory,
            AnnualReturn = basis.AnnualReturn,
            AnnualVolatility = basis.AnnualVolatility,
            AverageMonthlyDeposit = Koruna.Round(basis.AverageDeposit),
            DepositTrendAnnual = Koruna.Round(basis.DepositTrendAnnual),
        };
    }
}
