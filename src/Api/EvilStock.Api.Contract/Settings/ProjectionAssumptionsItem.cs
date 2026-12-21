using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Api.Contract.Settings;

/// <summary>
/// The prior of a projection: the assumption of each asset kind and the months of history that weigh as much as it.
/// </summary>
public sealed record ProjectionAssumptionsItem
{
    public required KindAssumptionItem Currency { get; init; }

    public required KindAssumptionItem Fund { get; init; }

    public required KindAssumptionItem Stock { get; init; }

    public required KindAssumptionItem Crypto { get; init; }

    [Range(ProjectionAssumptions.MinPriorMonths, ProjectionAssumptions.MaxPriorMonths)]
    public required int PriorMonths { get; init; }
}
