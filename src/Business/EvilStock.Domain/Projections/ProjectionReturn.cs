using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The mean monthly log return a projection simulates. Anchored, it is the history's mean and the prior of the asset
/// kinds weighed by <see cref="HistoryWeight"/>; from the history alone, the history's mean; from the prior alone, the
/// prior.
/// </summary>
public sealed record ProjectionReturn(double PriorLogReturn, double HistoryWeight, double MeanLogReturn)
{
    /// <summary>
    /// The months of history that weigh as much as the prior.
    /// </summary>
    public const int PriorMonths = 120;

    private const double DefaultAssumption = 0.07;

    public double PriorAnnualReturn => Math.Exp(12 * this.PriorLogReturn) - 1;

    public double AnnualReturn => Math.Exp(12 * this.MeanLogReturn) - 1;

    public static ProjectionReturn Of(ProjectionBasis basis, ProjectionModel model, IReadOnlyList<KindValue> kinds)
    {
        var prior = Prior(kinds);
        var weight = basis.Months / (double)(basis.Months + PriorMonths);
        var mean = model switch
        {
            ProjectionModel.Anchored => (weight * basis.MeanLogReturn) + ((1 - weight) * prior),
            ProjectionModel.History => basis.MeanLogReturn,
            ProjectionModel.Prior => prior,
            _ => throw new UnreachableException(),
        };

        return new ProjectionReturn(prior, weight, mean);
    }

    /// <summary>
    /// The monthly log returns of the assumed annual returns of the kinds, weighed by their values above zero; the
    /// default assumption without any.
    /// </summary>
    public static double Prior(IReadOnlyList<KindValue> kinds)
    {
        var held = kinds.Where(static kind => kind.Value > 0).ToList();
        var total = held.Sum(static kind => kind.Value);

        if (total == 0)
            return MonthlyLog(DefaultAssumption);

        return held.Sum(kind => (double)(kind.Value / total) * MonthlyLog(Assumption(kind.Kind)));
    }

    /// <summary>
    /// The assumed nominal annual return of a kind.
    /// </summary>
    private static double Assumption(AssetKind kind)
    {
        return kind switch
        {
            AssetKind.Currency => 0.03,
            AssetKind.Fund or AssetKind.Stock or AssetKind.Crypto => DefaultAssumption,
            _ => throw new UnreachableException(),
        };
    }

    private static double MonthlyLog(double annual)
    {
        return Math.Log(1 + annual) / 12;
    }
}
