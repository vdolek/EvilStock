using System.Net;
using System.Net.Http.Headers;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Tests.Trading212;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class WalletSpacingHandlerTests
{
    [Test]
    public async Task ARequestRefusedAsTooFastFailedOrUnavailableIsAskedAgainAtMostThreeTimes()
    {
        using var recovering = new FakeHandler();
        using var refusing = new FakeHandler();

        recovering.Responses.Enqueue(TooMany());
        recovering.Responses.Enqueue(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        recovering.Responses.Enqueue(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        recovering.Responses.Enqueue(FakeHandler.Json("{}"));

        for (var index = 0; index < 4; index++)
            refusing.Responses.Enqueue(TooMany());

        using var recovered = await Send(recovering);
        using var refused = await Send(refusing);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(recovered.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests), "a source that keeps refusing fails the network");
            Assert.That(refusing.Requests, Has.Count.EqualTo(4));
        }
    }

    [Test]
    public async Task TheNodeRealNodesOfBothNetworksAreSpacedAsOneHost()
    {
        var clock = new RecordingClock();
        var spacing = new WalletRequestSpacing(Options.Create(new WalletOptions { RequestSpacing = TimeSpan.Zero }), clock);

        await spacing.Wait(WalletHosts.NodeRealEthereum.Host, CancellationToken.None);
        await spacing.Wait(WalletHosts.NodeRealBnbSmartChain.Host, CancellationToken.None);
        await spacing.Wait(WalletHosts.Xrpl.Host, CancellationToken.None);

        Assert.That(clock.Delays, Is.EqualTo([TimeSpan.FromSeconds(2)]), "the nodes share one key and one limit of the free plan");
    }

    [Test]
    public async Task ARequestWhoseConnectionBreaksIsAskedAgain()
    {
        using var inner = new FailingHandler(failures: 2, FakeHandler.Json("{}"));

        using var response = await Send(inner);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(inner.Attempts, Is.EqualTo(3));
        }
    }

    [Test]
    public async Task AnAnswerOverTheLimitIsNotAskedAgain()
    {
        using var inner = new FailingHandler(failures: 0, new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[WalletSpacingHandler.MaxResponse + 1]) });

        await Assert.ThatAsync(async () => await Send(inner), Throws.TypeOf<HttpRequestException>());
        Assert.That(inner.Attempts, Is.EqualTo(1), "an answer over the limit fails the network at once");
    }

    private static async Task<HttpResponseMessage> Send(HttpMessageHandler inner)
    {
        var spacing = new WalletRequestSpacing(Options.Create(new WalletOptions { RequestSpacing = TimeSpan.Zero }), TimeProvider.System);
        using var http = new HttpClient(new WalletSpacingHandler(spacing, TimeProvider.System) { InnerHandler = inner, Backoff = TimeSpan.Zero }, disposeHandler: false);

        return await http.PostAsJsonAsync(new Uri("https://example.com/"), new { method = "test" });
    }

    private static HttpResponseMessage TooMany()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);

        return response;
    }

    private sealed class FailingHandler(int failures, HttpResponseMessage response) : HttpMessageHandler
    {
        public int Attempts { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.CompletedTask;

            return ++this.Attempts <= failures
                ? throw new HttpRequestException(HttpRequestError.ConnectionError, "The connection was reset.")
                : response;
        }
    }

    /// <summary>
    /// A clock that stands still and lets every delay pass at once, recording it.
    /// </summary>
    private sealed class RecordingClock : TimeProvider
    {
        private readonly DateTimeOffset now = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

        public List<TimeSpan> Delays { get; } = [];

        public override DateTimeOffset GetUtcNow()
        {
            return this.now;
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            this.Delays.Add(dueTime);

            return base.CreateTimer(callback, state, TimeSpan.Zero, period);
        }
    }
}
