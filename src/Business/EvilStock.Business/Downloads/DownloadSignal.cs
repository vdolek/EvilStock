using System.Threading.Channels;

namespace EvilBrains.EvilStock.Business.Downloads;

internal abstract class DownloadSignal : IDownloadSignal
{
    private readonly Channel<bool> wakeUps = Channel.CreateBounded<bool>(new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    private readonly System.Threading.Lock gate = new();

    private readonly HashSet<Guid> requested = [];

    private readonly HashSet<Guid?> running = [];

    private bool everyone;

    public bool IsRunning(Guid? userId)
    {
        lock (this.gate)
        {
            var asked = this.everyone || (userId is { } id ? this.requested.Contains(id) : this.requested.Count > 0);

            return asked || this.running.Contains(userId);
        }
    }

    public void Request(Guid? userId)
    {
        lock (this.gate)
        {
            if (userId is { } id)
                this.requested.Add(id);
            else
                this.everyone = true;
        }

        this.wakeUps.Writer.TryWrite(item: true);
    }

    public void MarkRunning(Guid? userId, bool value)
    {
        lock (this.gate)
        {
            if (value)
                this.running.Add(userId);
            else
                this.running.Remove(userId);
        }
    }

    public async Task<DownloadRequests> Wait(TimeSpan timeout, TimeProvider clock, CancellationToken token)
    {
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(token);

        var woken = this.wakeUps.Reader.WaitToReadAsync(waiting.Token).AsTask();
        var elapsed = Task.Delay(timeout, clock, waiting.Token);

        await Task.WhenAny(woken, elapsed);
        await waiting.CancelAsync();

        token.ThrowIfCancellationRequested();
        this.wakeUps.Reader.TryRead(out _);

        lock (this.gate)
        {
            if (!this.everyone && this.requested.Count == 0)
                return DownloadRequests.None;

            var requests = new DownloadRequests(this.everyone, this.requested.ToHashSet());

            this.everyone = false;
            this.requested.Clear();

            return requests;
        }
    }
}
