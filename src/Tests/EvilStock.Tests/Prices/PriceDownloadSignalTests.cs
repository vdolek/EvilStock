using EvilBrains.EvilStock.Business.Prices;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceDownloadSignalTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(100);

    [Test]
    public async Task ANotificationBeforeTheWaitEndsIt()
    {
        var signal = new PriceDownloadSignal();

        signal.Notify();

        Assert.That(await signal.Wait(Long, TimeProvider.System, CancellationToken.None), Is.True);
    }

    [Test]
    public async Task ANotificationDuringTheWaitEndsIt()
    {
        var signal = new PriceDownloadSignal();
        var waiting = signal.Wait(Long, TimeProvider.System, CancellationToken.None);

        signal.Notify();

        Assert.That(await waiting, Is.True);
    }

    [Test]
    public async Task NotificationsBeforeAWaitEndOnlyThatWait()
    {
        var signal = new PriceDownloadSignal();

        signal.Notify();
        signal.Notify();

        var first = await signal.Wait(Long, TimeProvider.System, CancellationToken.None);
        var second = await signal.Wait(Short, TimeProvider.System, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.True);
            Assert.That(second, Is.False, "notifications before a wait collapse into one");
        }
    }

    [Test]
    public async Task WithoutANotificationTheWaitEndsAtTheTimeout()
    {
        var signal = new PriceDownloadSignal();

        Assert.That(await signal.Wait(Short, TimeProvider.System, CancellationToken.None), Is.False);
    }
}
