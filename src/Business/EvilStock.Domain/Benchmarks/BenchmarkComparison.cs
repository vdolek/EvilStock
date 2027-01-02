using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// A selection's history against a benchmark.
/// </summary>
public static class BenchmarkComparison
{
    /// <summary>
    /// The benchmark over the period of the <paramref name="history"/>; none where the benchmark has no level on the day
    /// before the period. The shadow portfolio starts with the selection's value and buys or sells the benchmark at the
    /// level of the day's end for every flow into or out of the selection.
    /// </summary>
    public static BenchmarkOutcome? Calculate(History history, BenchmarkSeries series)
    {
        var period = history.Period;
        var dayBefore = period.From.AddDays(-1);

        if (series.Level(dayBefore) is not { } startLevel || startLevel <= 0)
            return null;

        var flows = Flows(history);
        var units = (double)period.StartValue / startLevel;
        var level = startLevel;
        List<BenchmarkDay> days = [];

        foreach (var day in history.Days)
        {
            level = series.Level(day.Day) ?? level;

            if (flows.TryGetValue(day.Day, out var flow))
                units += (double)flow / level;

            days.Add(new BenchmarkDay(day.Day, (level / startLevel) - 1, (decimal)(units * level)));
        }

        var length = period.To.DayNumber - dayBefore.DayNumber;
        var periodReturn = days.Count > 0 ? days[^1].Return : 0;
        var shadowValue = days.Count > 0 ? days[^1].ShadowValue : period.StartValue;
        // The shadow trades at the level of the day's end, so its flows count from there.
        var dayFlows = flows
            .OrderBy(static flow => flow.Key)
            .Select(flow => new DayFlow(flow.Key.DayNumber - dayBefore.DayNumber, flow.Value))
            .ToList();
        var moneyWeighted = Peak(period.StartValue, days, flows).Emptied(shadowValue) ? null : MoneyWeightedReturn.Rate(period.StartValue, dayFlows, length, shadowValue);

        return new BenchmarkOutcome(
            days,
            periodReturn,
            AnnualReturn.OrDefault(periodReturn, dayBefore, period.To),
            shadowValue,
            moneyWeighted,
            moneyWeighted is { } rate ? AnnualReturn.OrDefault(rate, dayBefore, period.To) : null);
    }

    private static ValuePeak Peak(decimal startValue, List<BenchmarkDay> days, Dictionary<DateOnly, decimal> flows)
    {
        var peak = new ValuePeak();

        peak.Start(startValue);

        foreach (var day in days)
            peak.Add(day.ShadowValue, -flows.GetValueOrDefault(day.Day));

        return peak;
    }

    /// <summary>
    /// The net flow into the selection on each day with one.
    /// </summary>
    private static Dictionary<DateOnly, decimal> Flows(History history)
    {
        Dictionary<DateOnly, decimal> flows = [];

        foreach (var inflow in history.Inflows)
            flows[inflow.Day] = flows.GetValueOrDefault(inflow.Day) + inflow.Amount;

        foreach (var outflow in history.Outflows)
            flows[outflow.Day] = flows.GetValueOrDefault(outflow.Day) - outflow.Amount;

        foreach (var day in flows.Where(static flow => flow.Value == 0).Select(static flow => flow.Key).ToList())
            flows.Remove(day);

        return flows;
    }
}
