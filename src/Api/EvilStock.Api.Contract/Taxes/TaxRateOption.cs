using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A rate kind with the estimate of the taxes and the insurance at it; the uniform rate is unavailable where a year of
/// the report has none, and provisional before the last rate of December.
/// </summary>
public sealed record TaxRateOption
{
    public required TaxRateKind Kind { get; init; }

    public required bool Available { get; init; }

    public required bool Provisional { get; init; }

    public required decimal Estimate { get; init; }

    /// <summary>
    /// The available kind with the lower estimate; the daily rate on a tie.
    /// </summary>
    public required bool Better { get; init; }
}
