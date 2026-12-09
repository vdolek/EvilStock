using System.Threading.Channels;

namespace EvilBrains.EvilStock.Business.Trading212;

/// <summary>
/// Asks the background download of this instance to run before its next check, and tells whether it runs.
/// </summary>
internal sealed class Trading212DownloadSignal
{
    private readonly Channel<bool> requests = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    private volatile bool running;

    /// <summary>
    /// Whether a download runs or was asked for.
    /// </summary>
    public bool Running => this.running || this.requests.Reader.Count > 0;

    public void Request()
    {
        this.requests.Writer.TryWrite(item: true);
    }

    public void MarkRunning(bool value)
    {
        this.running = value;
    }

    /// <summary>
    /// Waits for a request or the timeout, whichever comes first; answers whether a request came.
    /// </summary>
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
