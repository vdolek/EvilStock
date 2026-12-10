namespace EvilBrains.EvilStock.Business.Prices.Binance;

/// <summary>
/// Until when Binance asked the instance to send nothing.
/// </summary>
internal sealed class BinanceLimit
{
    private long blockedUntil;

    public DateTimeOffset BlockedUntil
    {
        get => new(Interlocked.Read(ref this.blockedUntil), TimeSpan.Zero);
        set => Interlocked.Exchange(ref this.blockedUntil, value.UtcTicks);
    }
}
