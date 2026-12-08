using System.Net;
using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Auth;

public class SignInRateLimitTests
{
    [Test]
    public async Task TheSixthSignInOfAMinuteFromOneClientIsRefused()
    {
        var connectionString = await TestDatabase.CreateDatabase("sign_in_rate_limit");
        await using var host = new EvilStockHost(connectionString);
        using var client = host.CreateBrowserClient();
        var statuses = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 6; attempt++)
        {
            using var response = await client.PostAsJsonAsync(EvilStockHost.Login, new LoginRequest { Email = "nobody@example.com", Password = "wrong-password-123" });
            statuses.Add(response.StatusCode);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(statuses[4], Is.EqualTo(HttpStatusCode.Locked), "five failures lock the e-mail for the client");
            Assert.That(statuses[5], Is.EqualTo(HttpStatusCode.TooManyRequests), "five sign-ins a minute pass per client");
        }
    }
}
