using System.Net;
using EvilBrains.EvilStock.Api.Auth;
using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Auth;

public class SignInHostTests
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

    [Test]
    public async Task ReadsOfTheSignInSpendNoSignIn()
    {
        var connectionString = await TestDatabase.CreateDatabase("sign_in_reads");
        await using var host = new EvilStockHost(connectionString);
        using var client = host.CreateBrowserClient();

        for (var attempt = 0; attempt < 70; attempt++)
        {
            using var read = await client.GetAsync(EvilStockHost.Login);
            using var refresh = await client.GetAsync(new Uri(AuthRoutes.RefreshPath, UriKind.Relative));
        }

        using var response = await client.PostAsJsonAsync(EvilStockHost.Login, new LoginRequest { Email = "nobody@example.com", Password = "wrong-password-123" });

        Assert.That(response.StatusCode, Is.Not.EqualTo(HttpStatusCode.TooManyRequests), "only a write spends the windows of /api/auth");
    }

    [Test]
    public async Task ASignInEndsTheSessionWhoseCookieItReplaces()
    {
        var connectionString = await TestDatabase.CreateDatabase("sign_in_replaces");
        await using var host = new EvilStockHost(connectionString);
        using var client = host.CreateBrowserClient(handleCookies: false);
        var credentials = new LoginRequest { Email = EvilStockHost.SeedEmail, Password = EvilStockHost.SeedPassword };

        using var first = await client.PostAsJsonAsync(EvilStockHost.Login, credentials);
        var previous = $"{AuthCookies.Refresh}={AuthCookieReader.RefreshToken(first)}";

        using var second = new HttpRequestMessage(HttpMethod.Post, EvilStockHost.Login) { Content = JsonContent.Create(credentials), Headers = { { "Cookie", previous } } };
        using var signedInAgain = await client.SendAsync(second);

        using var refresh = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/auth/refresh", UriKind.Relative)) { Headers = { { "Cookie", previous } } };
        using var refreshed = await client.SendAsync(refresh);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(signedInAgain.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(refreshed.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "a sign-in over a live session leaves no orphaned refresh token");
        }
    }
}
