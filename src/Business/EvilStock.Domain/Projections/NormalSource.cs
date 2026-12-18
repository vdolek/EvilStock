namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// Standard normal numbers from a seeded <see cref="Random"/> by the Box–Muller transform.
/// </summary>
public sealed class NormalSource(int seed)
{
    private readonly Random random = new(seed);

    private double? spare;

    public double Next()
    {
        if (this.spare is { } value)
        {
            this.spare = null;

            return value;
        }

        // 1 − u lies in (0, 1], so its logarithm is finite.
        var radius = Math.Sqrt(-2 * Math.Log(1 - this.random.NextDouble()));
        var angle = 2 * Math.PI * this.random.NextDouble();

        this.spare = radius * Math.Sin(angle);

        return radius * Math.Cos(angle);
    }
}
