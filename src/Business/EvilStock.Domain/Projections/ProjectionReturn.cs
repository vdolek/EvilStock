using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The mean and the deviation of the monthly log return a projection simulates. Anchored, the mean is the history's
/// and the prior of the asset kinds weighed by <see cref="HistoryWeight"/>; from the history alone, the history's.
/// Both take the history's deviation. From the prior alone, the mean and the deviation are the prior's. The prior
/// comes from the <see cref="ProjectionAssumptions"/>.
/// </summary>
public sealed record ProjectionReturn(double PriorLogReturn, double PriorDeviation, double HistoryWeight, double MeanLogReturn, double Deviation)
{
    public double PriorAnnualReturn => Math.Exp(12 * this.PriorLogReturn) - 1;

    public double PriorAnnualVolatility => this.PriorDeviation * Math.Sqrt(12);

    public double AnnualReturn => Math.Exp(12 * this.MeanLogReturn) - 1;

    public static ProjectionReturn Of(ProjectionBasis basis, ProjectionModel model, IReadOnlyList<KindValue> kinds, ProjectionAssumptions assumptions)
    {
        var shares = Shares(kinds, assumptions);
        var prior = shares.Sum(static share => share.Weight * MonthlyLog(share.Assumption.AnnualReturn));
        var priorDeviation = shares.Sum(static share => share.Weight * share.Assumption.AnnualVolatility) / Math.Sqrt(12);
        var weight = basis.Months / (double)(basis.Months + assumptions.PriorMonths);

        return model switch
        {
            ProjectionModel.Anchored => new ProjectionReturn(prior, priorDeviation, weight, (weight * basis.MeanLogReturn) + ((1 - weight) * prior), basis.Deviation),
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
