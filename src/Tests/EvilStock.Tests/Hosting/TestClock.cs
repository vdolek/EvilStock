namespace EvilBrains.EvilStock.Tests.Hosting;

internal sealed class TestClock : TimeProvider
{
    public TimeSpan Offset { get; set; }

    public override DateTimeOffset GetUtcNow()
    {
        return base.GetUtcNow() + this.Offset;
    }
}
