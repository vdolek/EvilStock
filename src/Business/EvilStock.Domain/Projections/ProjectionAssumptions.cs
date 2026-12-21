using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The prior of a projection: the assumption of each asset kind and the months of history that weigh as much as it.
/// A selection with no value above zero takes the assumption of funds.
/// </summary>
public sealed record ProjectionAssumptions(KindAssumption Currency, KindAssumption Fund, KindAssumption Stock, KindAssumption Crypto, int PriorMonths)
{
    public const int MinPriorMonths = 1;

    public const int MaxPriorMonths = 600;

    public static readonly ProjectionAssumptions Default = new(
        new KindAssumption(0.03, 0),
        new KindAssumption(0.07, 0.16),
        new KindAssumption(0.07, 0.30),
        new KindAssumption(0.07, 0.70),
        120);

    /// <summary>
    /// False also for a kind that stored JSON left out.
    /// </summary>
    public bool IsValid =>
        this.Currency is { IsValid: true }
            && this.Fund is { IsValid: true }
            && this.Stock is { IsValid: true }
            && this.Crypto is { IsValid: true }
            && this.PriorMonths is >= MinPriorMonths and <= MaxPriorMonths;

    public KindAssumption Of(AssetKind kind)
    {
        return kind switch
        {
            AssetKind.Currency => this.Currency,
            AssetKind.Fund => this.Fund,
            AssetKind.Stock => this.Stock,
            AssetKind.Crypto => this.Crypto,
            _ => throw new UnreachableException(),
        };
    }
}
