namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The assumed nominal annual return and volatility of an asset kind, as fractions.
/// </summary>
public sealed record KindAssumption(double AnnualReturn, double AnnualVolatility)
{
    public const double MinReturn = -0.5;

    public const double MaxReturn = 0.5;

    public const double MaxVolatility = 2;

    public bool IsValid => this.AnnualReturn is >= MinReturn and <= MaxReturn && this.AnnualVolatility is >= 0 and <= MaxVolatility;
}
