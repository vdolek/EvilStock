using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The mean and the deviation of the monthly log return a projection simulates. Anchored, the mean is the history's
/// and the prior of the asset kinds weighed by <see cref="HistoryWeight"/>, and the variance is theirs weighed by the
/// months of history against <see cref="VolatilityPriorMonths"/>. From the history alone, the mean and the deviation are
/// the history's; from the prior alone, the prior's. The prior comes from the <see cref="ProjectionAssumptions"/>.
/// </summary>
public sealed record ProjectionReturn(double PriorLogReturn, double PriorDeviation, double HistoryWeight, double MeanLogReturn, double Deviation)
{
    /// <summary>
    /// The months of history whose variance weighs as much as the prior's in the anchored projection.
    /// </summary>
    public const int VolatilityPriorMonths = 12;

    public double PriorAnnualReturn => Math.Exp(12 * this.PriorLogReturn) - 1;

    public double PriorAnnualVolatility => this.PriorDeviation * Math.Sqrt(12);

    public double AnnualReturn => Math.Exp(12 * this.MeanLogReturn) - 1;

    public static ProjectionReturn Of(ProjectionBasis basis, ProjectionModel model, IReadOnlyList<KindValue> kinds, ProjectionAssumptions assumptions)
    {
        var shares = Shares(kinds, assumptions);
        var prior = shares.Sum(static share => share.Weight * MonthlyLog(share.Assumption.AnnualReturn));
        var priorDeviation = shares.Sum(static share => share.Weight * share.Assumption.AnnualVolatility) / Math.Sqrt(12);
        var weight = basis.Months / (double)(basis.Months + assumptions.PriorMonths);

        var varianceWeight = basis.Months / (double)(basis.Months + VolatilityPriorMonths);
        var anchoredDeviation = Math.Sqrt((varianceWeight * basis.Deviation * basis.Deviation) + ((1 - varianceWeight) * priorDeviation * priorDeviation));

        return model switch
        {
            ProjectionModel.Anchored => new ProjectionReturn(prior, priorDeviation, weight, (weight * basis.MeanLogReturn) + ((1 - weight) * prior), anchoredDeviation),
            ProjectionModel.History => new ProjectionReturn(prior, priorDeviation, weight, basis.MeanLogReturn, basis.Deviation),
            ProjectionModel.Prior => new ProjectionReturn(prior, priorDeviation, weight, prior, priorDeviation),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The assumptions of the kinds with their shares of the value above zero; the funds' assumption without any. The
    /// deviation of the prior is the shares' mean of the volatilities.
    /// </summary>
    private static List<Share> Shares(IReadOnlyList<KindValue> kinds, ProjectionAssumptions assumptions)
    {
        var held = kinds.Where(static kind => kind.Value > 0).ToList();
        var total = held.Sum(static kind => kind.Value);

        if (total == 0)
            return [new Share(1, assumptions.Fund)];

        return held.ConvertAll(kind => new Share((double)(kind.Value / total), assumptions.Of(kind.Kind)));
    }

    private static double MonthlyLog(double annual)
    {
        return Math.Log(1 + annual) / 12;
    }

    private sealed record Share(double Weight, KindAssumption Assumption);
}
