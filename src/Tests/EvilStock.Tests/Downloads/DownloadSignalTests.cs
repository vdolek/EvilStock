using EvilBrains.EvilStock.Business.Prices;

namespace EvilBrains.EvilStock.Tests.Downloads;

public class DownloadSignalTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(100);

    [Test]
    public async Task ARequestBeforeTheWaitEndsIt()
    {
        var signal = new PriceDownloadSignal();

        signal.Request();

        Assert.That(await signal.Wait(Long, TimeProvider.System, CancellationToken.None), Is.True);
    }

    [Test]
    public async Task ARequestDuringTheWaitEndsIt()
    {
        var signal = new PriceDownloadSignal();
        var waiting = signal.Wait(Long, TimeProvider.System, CancellationToken.None);

        signal.Request();

        Assert.That(await waiting, Is.True);
    }

    [Test]
    public async Task RequestsBeforeAWaitEndOnlyThatWait()
    {
        var signal = new PriceDownloadSignal();

        signal.Request();
        signal.Request();

        var first = await signal.Wait(Long, TimeProvider.System, CancellationToken.None);
        var second = await signal.Wait(Short, TimeProvider.System, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.True);
            Assert.That(second, Is.False, "notifications before a wait collapse into one");
        }
    }

    [Test]
    public async Task WithoutARequestTheWaitEndsAtTheTimeout()
    {
        var signal = new PriceDownloadSignal();

        Assert.That(await signal.Wait(Short, TimeProvider.System, CancellationToken.None), Is.False);
    }
}
