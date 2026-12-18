namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The uniform rate of a year; provisional until the rate of the last day of December is known.
/// </summary>
public sealed record TaxUniformRate(decimal Rate, bool Provisional);
