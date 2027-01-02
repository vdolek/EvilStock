using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Benchmarks;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Benchmarks;

internal sealed class BenchmarkService(ApplicationDbContext dbContext, TimeProvider clock) : IBenchmarkService
{
    public async Task<BenchmarkComparisonResult> GetBenchmarkComparison(
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly? to,
        IReadOnlyList<Benchmark> benchmarks,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (InvestmentSelection.RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        if (selectionQuery.IsMixed)
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, _) = await InvestmentSelection.Resolve(dbContext, selectionQuery, token);
        var inputs = await HistoryInputs.Load(dbContext, lastDay, token);
        var (history, firstDay) = Calculate(inputs, selection, from, lastDay);
        var chosen = benchmarks.Distinct().ToList();

        // Inflation is dated to the last day of its month, so the month the range ends in is read too.
        var monthEnd = new DateOnly(lastDay.Year, lastDay.Month, DateTime.DaysInMonth(lastDay.Year, lastDay.Month));
        var values = await dbContext.BenchmarkValues
            .Where(value => chosen.Contains(value.Benchmark) && value.Day <= (value.Benchmark == Benchmark.CzechInflation ? monthEnd : lastDay))
            .OrderBy(static value => value.Day)
            .ToListAsync(token);
        var euroRates = inputs.Prices
            .Where(static price => price.AssetId == Asset.EurId)
            .OrderBy(static price => price.Day)
            .Select(static price => new DayClose(price.Day, price.Close))
            .ToList();
        var selectionYears = YearReturns.Calculate(history.Days.Select(static day => new DayReturn(day.Day, day.TimeWeightedReturn)).ToArray());

        using var span = Spans.Source.StartActivity("Compare benchmarks");

        span?.SetTag("benchmarks", chosen.Count);
        span?.SetTag("days", history.Days.Count);

        return new BenchmarkComparisonItem
        {
            Period = InvestmentHistoryService.PeriodItem(history.Period),
            FirstDay = firstDay,
            Value = history.Days.Count > 0 ? Koruna.Round(history.Days[^1].Value) : history.Period.StartValue,
            Days = SelectionDays(history),
            Years = selectionYears.Select(static year => new BenchmarkYearItem { Year = year.Year, From = year.From, To = year.To, Return = year.Return }).ToArray(),
            Benchmarks = chosen
                .Select(benchmark =>
                {
                    var own = values.FindAll(value => value.Benchmark == benchmark);

                    return new BenchmarkItem
                    {
                        Benchmark = benchmark,
                        FirstDay = own.Count > 0 ? own[0].Day : null,
                        LastDay = own.Count > 0 ? own[^1].Day : null,
                        Result = Result(history, selectionYears, Series(benchmark, own, euroRates, history.Period)),
                    };
                })
                .ToArray(),
            AssetsWithoutPrice = inputs.Symbols(history.AssetsWithoutPrice),
        };
    }

    /// <summary>
    /// The history of the selection, from its first transaction where <paramref name="from"/> is before it.
    /// </summary>
    private static SelectionHistory Calculate(HistoryInputs inputs, HashSet<Guid> selection, DateOnly? from, DateOnly lastDay)
    {
        using var span = Spans.Source.StartActivity("Calculate history");

        span?.SetTag("portfolios", selection.Count);

        var calculated = InvestmentHistory.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, [], from, lastDay);

        var total = calculated.Total;
        var history = from > total.Period.From ? calculated.Selected : total;

        var firstDay = inputs.Transactions
            .Where(transaction => selection.Contains(transaction.PortfolioId))
            .Min(static transaction => (DateOnly?)transaction.Day);

        return new SelectionHistory(history, firstDay);
    }

    /// <summary>
    /// The levels of the benchmark from the day before the period to its end.
    /// </summary>
    private static BenchmarkSeries Series(Benchmark benchmark, List<BenchmarkValue> values, List<DayClose> euroRates, HistoryPeriod period)
    {
        var closes = values.ConvertAll(static value => new DayClose(value.Day, value.Value));
        var first = period.From.AddDays(-1);

        return benchmark switch
        {
            Benchmark.CzechInflation => BenchmarkLevels.FromInflation(closes, first, period.To),
            Benchmark.SavingsAccount => BenchmarkLevels.FromRates(closes, first, period.To),
            Benchmark.Sp500 or Benchmark.MsciWorld or Benchmark.MsciAcwi or Benchmark.Nasdaq100 or Benchmark.Bitcoin =>
                BenchmarkLevels.FromPrices(closes, euroRates, first, period.To),
            _ => throw new UnreachableException(),
        };
    }

    private static BenchmarkResultItem? Result(History history, IReadOnlyList<YearReturn> selectionYears, BenchmarkSeries series)
    {
        if (history.Days.Count == 0 || BenchmarkComparison.Calculate(history, series) is not { } outcome)
            return null;

        var period = history.Period;
        var years = YearReturns.Calculate(outcome.Days.Select(static day => new DayReturn(day.Day, day.Return)).ToArray());

        return new BenchmarkResultItem
        {
            Return = outcome.Return,
            ReturnAnnual = outcome.ReturnAnnual,
            ReturnDifference = period.TimeWeightedReturn - outcome.Return,
            ReturnDifferenceAnnual = period.TimeWeightedReturnAnnual - outcome.ReturnAnnual,
            ShadowValue = Koruna.Round(outcome.ShadowValue),
            MoneyWeightedReturn = outcome.MoneyWeightedReturn,
            MoneyWeightedReturnAnnual = outcome.MoneyWeightedReturnAnnual,
            ValueDifference = Koruna.Round(history.Days[^1].Value - outcome.ShadowValue),
            Days = outcome.Days.Select(static day => new BenchmarkDayItem { Return = day.Return, ShadowValue = Koruna.Round(day.ShadowValue) }).ToArray(),
            Years = years
                .Select((year, index) => new BenchmarkYearReturnItem
                {
                    Year = year.Year,
                    Return = year.Return,
                    Difference = selectionYears[index].Return - year.Return,
                })
                .ToArray(),
        };
    }

    /// <summary>
    /// The days of the selection with the value at the start of the period plus the flows since.
    /// </summary>
    private static List<BenchmarkSelectionDayItem> SelectionDays(History history)
    {
        var flows = history.Inflows
            .Select(static inflow => new DayClose(inflow.Day, inflow.Amount))
            .Concat(history.Outflows.Select(static outflow => new DayClose(outflow.Day, -outflow.Amount)))
            .GroupBy(static flow => flow.Day)
            .ToDictionary(static group => group.Key, static group => group.Sum(static flow => flow.Close));
        var deposited = history.Period.StartValue;
        List<BenchmarkSelectionDayItem> days = [];

        foreach (var day in history.Days)
        {
            deposited += flows.GetValueOrDefault(day.Day);
            days.Add(new BenchmarkSelectionDayItem
            {
                Day = day.Day,
                Value = Koruna.Round(day.Value),
                Deposited = Koruna.Round(deposited),
                TimeWeightedReturn = day.TimeWeightedReturn,
            });
        }

        return days;
    }

    /// <summary>
    /// The history of the period and the day of the selection's first transaction.
    /// </summary>
    private sealed record SelectionHistory(History History, DateOnly? FirstDay);
}
