using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Api.Contract.Settings;

/// <summary>
/// The assumed nominal annual return and volatility of an asset kind, as fractions.
/// </summary>
public sealed record KindAssumptionItem
{
    [Range(KindAssumption.MinReturn, KindAssumption.MaxReturn)]
    public required double AnnualReturn { get; init; }

    [Range(0, KindAssumption.MaxVolatility)]
    public required double AnnualVolatility { get; init; }
}
