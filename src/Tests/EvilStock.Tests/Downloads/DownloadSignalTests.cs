using EvilBrains.EvilStock.Business.Prices;

namespace EvilBrains.EvilStock.Tests.Downloads;

public class DownloadSignalTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(10);

    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(100);

    private static readonly Guid First = Guid.CreateVersion7();

    private static readonly Guid Second = Guid.CreateVersion7();

    [Test]
    public async Task ARequestBeforeTheWaitEndsIt()
    {
        var signal = new PriceDownloadSignal();

        signal.Request(userId: null);

        Assert.That((await signal.Wait(Long, TimeProvider.System, CancellationToken.None)).Any, Is.True);
    }

    [Test]
    public async Task ARequestDuringTheWaitEndsIt()
    {
        var signal = new PriceDownloadSignal();
        var waiting = signal.Wait(Long, TimeProvider.System, CancellationToken.None);

        signal.Request(First);

        Assert.That((await waiting).Any, Is.True);
    }

    [Test]
    public async Task RequestsBeforeAWaitEndOnlyThatWait()
    {
        var signal = new PriceDownloadSignal();

        signal.Request(First);
        signal.Request(Second);

        var first = await signal.Wait(Long, TimeProvider.System, CancellationToken.None);
        var second = await signal.Wait(Short, TimeProvider.System, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Users, Is.EquivalentTo([First, Second]));
            Assert.That(second.Any, Is.False, "requests before a wait collapse into one");
        }
    }

    [Test]
    public async Task WithoutARequestTheWaitEndsAtTheTimeout()
    {
        var signal = new PriceDownloadSignal();

        Assert.That((await signal.Wait(Short, TimeProvider.System, CancellationToken.None)).Any, Is.False);
    }

    [Test]
    public async Task AUsersRequestRunsOnlyTheirDownloadAndTheOneOfNoUser()
    {
        var signal = new PriceDownloadSignal();

        signal.Request(First);

        var requests = await signal.Wait(Long, TimeProvider.System, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requests.Includes(First), Is.True);
            Assert.That(requests.Includes(Second), Is.False, "another user's download stays scheduled");
            Assert.That(requests.Includes(userId: null), Is.True, "a download of no user runs for anyone who asks");
        }
    }

    [Test]
    public async Task ATakenRequestShowsAsRunningUntilItsTurnEnds()
    {
        var signal = new PriceDownloadSignal();

        signal.Request(First);
        await signal.Wait(Long, TimeProvider.System, CancellationToken.None);

        var waiting = signal.IsRunning(First);

        signal.Release(First);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waiting, Is.True, "the worker may run other users first");
            Assert.That(signal.IsRunning(First), Is.False);
        }
    }

    [Test]
    public void ARunningDownloadShowsOnlyToItsUser()
    {
        var signal = new PriceDownloadSignal();

        signal.MarkRunning(First, value: true);

        var whileRunning = (First: signal.IsRunning(First), Second: signal.IsRunning(Second));

        signal.Request(userId: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(whileRunning.First, Is.True);
            Assert.That(whileRunning.Second, Is.False, "another user's download is not shown");
            Assert.That(signal.IsRunning(Second), Is.True, "a request for every user is pending for each");
        }
    }
}
