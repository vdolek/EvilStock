using EvilBrains.EvilStock.Api.Contract.Projections;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Settings;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Business.Projections;

internal sealed class ProjectionService(ApplicationDbContext dbContext, IUserSettingStore settings, TimeProvider clock) : IProjectionService
{
    public const int MaxYears = 30;

    public async Task<ProjectionResult> GetProjection(
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly to,
        DepositMode deposits,
        ProjectionModel model,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);

        if (InvestmentSelection.RangeFailure(from, today, today) is not null)
            return ProjectionFailure.FromOutOfRange;

        if (to <= today)
            return ProjectionFailure.ToNotInFuture;

        if (to > today.AddYears(MaxYears))
            return ProjectionFailure.ToTooFar;

        if (selectionQuery.IsMixed)
            return ProjectionFailure.MixedSelection;

        var selection = await InvestmentSelection.Resolve(dbContext, selectionQuery, token);
        var inputs = await HistoryInputs.Load(dbContext, today, token);
        var history = Calculate(inputs, selection.PortfolioIds, from, today);
        var basis = ProjectionBasis.Calculate(history);
        var assumptions = await settings.Read(UserSettingKeys.Projection, token);
        var expected = basis is null ? null : ProjectionReturn.Of(basis, model, Kinds(inputs, selection.PortfolioIds, today), assumptions);
        var last = history.Days[^1];
        var months = basis is null || expected is null ? [] : Simulate(basis, expected, last, ProjectionSteps.Between(today, to), deposits);

        return new ProjectionItem
        {
            History = history.Days
                .Where(day => day.Day.AddDays(1).Day == 1 || day == last)
                .Select(static day => new ProjectionHistoryItem { Day = day.Day, Value = Koruna.Round(day.Value), Invested = Koruna.Round(day.Invested) })
                .ToArray(),
            Months = months.Select(MonthItem).ToArray(),
            Basis = basis is null || expected is null ? null : BasisItem(basis, expected),
            AssetsWithoutPrice = inputs.Symbols(history.WithoutPriceAtEnd),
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

    /// <summary>
    /// Today's value of the selection in each asset kind.
    /// </summary>
    private static List<KindValue> Kinds(HistoryInputs inputs, HashSet<Guid> selection, DateOnly today)
    {
        using var span = Spans.Source.StartActivity("Calculate kinds");

        var set = Allocation.ByAssets(inputs.Assets, inputs.Prices, inputs.Transactions, selection, static asset => asset.Kind.ToString(), today, today);

        return set.Parts.Select(static part => new KindValue(Enum.Parse<AssetKind>(part.Key), part.Value)).ToList();
    }

    private static IReadOnlyList<ProjectedMonth> Simulate(ProjectionBasis basis, ProjectionReturn expected, HistoryDay today, IReadOnlyList<ProjectionStep> steps, DepositMode deposits)
    {
        using var span = Spans.Source.StartActivity("Simulate projection");

        span?.SetTag("paths", Projection.Paths);
        span?.SetTag("steps", steps.Count);

        return Projection.Simulate(basis, expected.MeanLogReturn, expected.Deviation, today.Value, today.Invested, steps, deposits);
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

    private static ProjectionBasisItem BasisItem(ProjectionBasis basis, ProjectionReturn expected)
    {
        return new ProjectionBasisItem
        {
            From = basis.From,
            To = basis.To,
            Months = basis.Months,
            ShortHistory = basis.ShortHistory,
            AnnualReturn = basis.AnnualReturn,
            AnnualVolatility = basis.AnnualVolatility,
            PriorAnnualReturn = expected.PriorAnnualReturn,
            PriorAnnualVolatility = expected.PriorAnnualVolatility,
            HistoryWeight = expected.HistoryWeight,
            ExpectedAnnualReturn = expected.AnnualReturn,
            AverageMonthlyDeposit = Koruna.Round(basis.AverageDeposit),
            DepositTrendAnnual = Koruna.Round(basis.DepositTrendAnnual),
        };
    }
}
