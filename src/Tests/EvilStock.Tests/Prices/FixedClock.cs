namespace EvilBrains.EvilStock.Tests.Prices;

internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow()
    {
        return this.Now;
    }
}
