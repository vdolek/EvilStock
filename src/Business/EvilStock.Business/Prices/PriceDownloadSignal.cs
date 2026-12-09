using System.Threading.Channels;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// Wakes the background download of this instance before its next check.
/// </summary>
internal sealed class PriceDownloadSignal
{
    private readonly Channel<bool> requests = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    public void Notify()
    {
        this.requests.Writer.TryWrite(item: true);
    }

    /// <summary>
    /// Waits for a notification or the timeout, whichever comes first; answers whether a notification came.
    /// </summary>
    public async Task<bool> Wait(TimeSpan timeout, TimeProvider clock, CancellationToken token)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(token);

        var notified = this.requests.Reader.WaitToReadAsync(waiting.Token).AsTask();
        var elapsed = Task.Delay(timeout, clock, waiting.Token);

        await Task.WhenAny(notified, elapsed);
        await waiting.CancelAsync();

        token.ThrowIfCancellationRequested();
        return this.requests.Reader.TryRead(out _);
    }
}
