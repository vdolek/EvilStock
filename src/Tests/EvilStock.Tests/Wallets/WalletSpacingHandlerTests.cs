using System.Net;
using System.Net.Http.Headers;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Tests.Trading212;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class WalletSpacingHandlerTests
{
    [Test]
    public async Task ARequestRefusedAsTooFastIsAskedAgainAtMostThreeTimes()
    {
        using var recovering = new FakeHandler();
        using var refusing = new FakeHandler();

        recovering.Responses.Enqueue(TooMany());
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

    private static async Task<HttpResponseMessage> Send(FakeHandler inner)
    {
        var spacing = new WalletRequestSpacing(Options.Create(new WalletOptions { RequestSpacing = TimeSpan.Zero }), TimeProvider.System);
        using var http = new HttpClient(new WalletSpacingHandler(spacing, TimeProvider.System) { InnerHandler = inner }, disposeHandler: false);

        return await http.PostAsJsonAsync(new Uri("https://example.com/"), new { method = "test" });
    }

    private static HttpResponseMessage TooMany()
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.Zero);

        return response;
    }
}
