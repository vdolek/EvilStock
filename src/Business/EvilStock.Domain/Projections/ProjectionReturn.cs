using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The mean and the deviation of the monthly log return a projection simulates. Anchored, the mean is the history's
/// and the prior of the asset kinds weighed by <see cref="HistoryWeight"/>; from the history alone, the history's.
/// Both take the history's deviation. From the prior alone, the mean and the deviation are the prior's.
/// </summary>
public sealed record ProjectionReturn(double PriorLogReturn, double PriorDeviation, double HistoryWeight, double MeanLogReturn, double Deviation)
{
    /// <summary>
    /// The months of history that weigh as much as the prior.
    /// </summary>
    public const int PriorMonths = 120;

    private static readonly Assumption Default = new(0.07, 0.16);

    public double PriorAnnualReturn => Math.Exp(12 * this.PriorLogReturn) - 1;

    public double PriorAnnualVolatility => this.PriorDeviation * Math.Sqrt(12);

    public double AnnualReturn => Math.Exp(12 * this.MeanLogReturn) - 1;

    public static ProjectionReturn Of(ProjectionBasis basis, ProjectionModel model, IReadOnlyList<KindValue> kinds)
    {
        var shares = Shares(kinds);
        var prior = shares.Sum(static share => share.Weight * MonthlyLog(share.Assumption.AnnualReturn));
        var priorDeviation = shares.Sum(static share => share.Weight * share.Assumption.AnnualVolatility) / Math.Sqrt(12);
        var weight = basis.Months / (double)(basis.Months + PriorMonths);

        return model switch
        {
            ProjectionModel.Anchored => new ProjectionReturn(prior, priorDeviation, weight, (weight * basis.MeanLogReturn) + ((1 - weight) * prior), basis.Deviation),
            ProjectionModel.History => new ProjectionReturn(prior, priorDeviation, weight, basis.MeanLogReturn, basis.Deviation),
            ProjectionModel.Prior => new ProjectionReturn(prior, priorDeviation, weight, prior, priorDeviation),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>
    /// The assumptions of the kinds with their shares of the value above zero; the default assumption without any. The
    /// deviation of the prior is the shares' mean of the volatilities.
    /// </summary>
    private static List<Share> Shares(IReadOnlyList<KindValue> kinds)
    {
        var held = kinds.Where(static kind => kind.Value > 0).ToList();
        var total = held.Sum(static kind => kind.Value);

        if (total == 0)
            return [new Share(1, Default)];

        return held.ConvertAll(kind => new Share((double)(kind.Value / total), AssumptionOf(kind.Kind)));
    }

    /// <summary>
    /// The assumed nominal annual return and volatility of a kind.
    /// </summary>
    private static Assumption AssumptionOf(AssetKind kind)
    {
        return kind switch
        {
            AssetKind.Currency => new Assumption(0.03, 0),
            AssetKind.Fund => Default,
            AssetKind.Stock => new Assumption(0.07, 0.30),
            AssetKind.Crypto => new Assumption(0.07, 0.70),
            _ => throw new UnreachableException(),
        };
    }

    private static double MonthlyLog(double annual)
    {
        return Math.Log(1 + annual) / 12;
    }

    private sealed record Assumption(double AnnualReturn, double AnnualVolatility);

    private sealed record Share(double Weight, Assumption Assumption);
}
