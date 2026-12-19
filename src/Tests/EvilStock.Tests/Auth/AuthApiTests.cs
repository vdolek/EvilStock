using System.Net;
using EvilBrains.EvilStock.Api.Auth;
using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Auth;

/// <summary>
/// Five sign-ins at most: the host lets one address try five a minute.
/// </summary>
public class AuthApiTests
{
    private static readonly Uri Accounts = new("/api/accounts", UriKind.Relative);

    private static readonly Uri Me = new("/api/auth/me", UriKind.Relative);

    private static readonly Uri Refresh = new("/api/auth/refresh", UriKind.Relative);

    private static readonly Uri Logout = new("/api/auth/logout", UriKind.Relative);

    private EvilStockHost host = null!;

    private HttpClient signedIn = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("auth_api");

        this.host = new EvilStockHost(connectionString);
        this.signedIn = await this.host.CreateSignedInClient();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.signedIn.Dispose();
        await this.host.DisposeAsync();
    }

    [Test]
    public async Task TheApiAnswersOnlyASignedInCaller()
    {
        using var anonymous = this.host.CreateBrowserClient();

        using var refused = await anonymous.GetAsync(Accounts);
        using var answered = await this.signedIn.GetAsync(Accounts);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "an endpoint without an attribute requires a sign-in");
            Assert.That(answered.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        }
    }

    [Test]
    public async Task TheSignedInUserIsReported()
    {
        var user = await this.signedIn.GetFromJsonAsync<SignedInUser>(Me);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(user?.Email, Is.EqualTo(EvilStockHost.SeedEmail));
            Assert.That(user?.AccessTokenExpires, Is.GreaterThan(DateTime.UtcNow));
        }
    }

    [TestCase(EvilStockHost.SeedEmail, "wrong-password-123")]
    [TestCase("nobody@example.com", EvilStockHost.SeedPassword)]
    public async Task WrongCredentialsAreUnauthorized(string email, string password)
    {
        using var client = this.host.CreateBrowserClient();

        using var response = await client.PostAsJsonAsync(EvilStockHost.Login, new LoginRequest { Email = email, Password = password });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(response.Headers.Contains("Set-Cookie"), Is.False, "a failed sign-in sets no cookie");
        }
    }

    [Test]
    public async Task ASignOutEndsTheSession()
    {
        using var client = this.host.CreateBrowserClient(handleCookies: false);

        using var login = await client.PostAsJsonAsync(
            EvilStockHost.Login,
            new LoginRequest { Email = EvilStockHost.SeedEmail.ToUpperInvariant(), Password = EvilStockHost.SeedPassword });
        var cookie = $"{AuthCookies.Refresh}={AuthCookieReader.RefreshToken(login)}";
        var access = AccessCookie(login);

        using var logout = new HttpRequestMessage(HttpMethod.Post, Logout) { Headers = { { "Cookie", cookie } } };
        using var loggedOut = await client.SendAsync(logout);

        using var refresh = new HttpRequestMessage(HttpMethod.Post, Refresh) { Headers = { { "Cookie", cookie } } };
        using var refreshed = await client.SendAsync(refresh);

        using var read = new HttpRequestMessage(HttpMethod.Get, Me) { Headers = { { "Cookie", access } } };
        using var answered = await client.SendAsync(read);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(login.StatusCode, Is.EqualTo(HttpStatusCode.OK), "the e-mail is matched without regard to case");
            Assert.That(loggedOut.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(refreshed.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "a signed-out refresh token is spent");
            Assert.That(answered.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "an access token dies with its session");
            Assert.That(SetCookies(login).Count(static value => value.StartsWith(AuthCookies.KnownDevice + "=", StringComparison.Ordinal)), Is.EqualTo(1), "a sign-in marks the browser as a known device");
            Assert.That(SetCookies(loggedOut).Any(static value => value.StartsWith(AuthCookies.KnownDevice + "=", StringComparison.Ordinal)), Is.False, "a sign-out keeps the browser known");
        }
    }

    [Test]
    public async Task OnlyTheOneAccessCookieIsTrusted()
    {
        using var client = this.host.CreateBrowserClient(handleCookies: false);

        using var login = await client.PostAsJsonAsync(EvilStockHost.Login, new LoginRequest { Email = EvilStockHost.SeedEmail, Password = EvilStockHost.SeedPassword });
        var access = AccessCookie(login);

        using var request = new HttpRequestMessage(HttpMethod.Get, Me) { Headers = { { "Cookie", $"{access}; {AuthCookies.Access}=planted" } } };
        using var response = await client.SendAsync(request);

        // A proxy in front may add Basic authentication to every request.
        using var basic = new HttpRequestMessage(HttpMethod.Get, Me) { Headers = { { "Cookie", access }, { "Authorization", "Basic dXNlcjpwYXNz" } } };
        using var answered = await client.SendAsync(basic);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "two cookies of one __Host- name mean one was planted");
            Assert.That(answered.StatusCode, Is.EqualTo(HttpStatusCode.OK), "an Authorization header of another scheme leaves the cookie in charge");
        }
    }

    [Test]
    public async Task ACrossSiteWriteIsForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Accounts)
        {
            Content = JsonContent.Create(new { platform = "Portu", name = "Klasický" }),
            Headers = { { "Sec-Fetch-Site", "cross-site" } },
        };

        using var response = await this.signedIn.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    private static string AccessCookie(HttpResponseMessage login)
    {
        return login.Headers
            .GetValues("Set-Cookie")
            .Single(static value => value.StartsWith(AuthCookies.Access + "=", StringComparison.Ordinal))
            .Split(';')[0];
    }

    private static IEnumerable<string> SetCookies(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Set-Cookie", out var values) ? values : [];
    }
}
