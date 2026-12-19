using System.Threading.Channels;

namespace EvilBrains.EvilStock.Business.Downloads;

internal abstract class DownloadSignal : IDownloadSignal
{
    private readonly Channel<bool> requests = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    private volatile bool running;

    public bool Running => this.running || this.requests.Reader.Count > 0;

    public void Request()
    {
        this.requests.Writer.TryWrite(item: true);
    }

    public void MarkRunning(bool value)
    {
        this.running = value;
    }

    public async Task<bool> Wait(TimeSpan timeout, TimeProvider clock, CancellationToken token)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(token);

        var requested = this.requests.Reader.WaitToReadAsync(waiting.Token).AsTask();
        var elapsed = Task.Delay(timeout, clock, waiting.Token);

        await Task.WhenAny(requested, elapsed);
        await waiting.CancelAsync();

        token.ThrowIfCancellationRequested();
        return this.requests.Reader.TryRead(out _);
    }
}
