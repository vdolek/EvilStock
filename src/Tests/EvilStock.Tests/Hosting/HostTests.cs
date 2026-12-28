using System.Diagnostics;
using System.Net;
using EvilBrains.EvilStock.Api.Contract.Hosting;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Hosting;

public class HostTests
{
    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateMigratedDatabase("host");

        this.host = new EvilStockHost(connectionString);
        this.client = this.host.CreateClient();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.client.Dispose();
        await this.host.DisposeAsync();
    }

    [Test]
    public async Task AnUnknownApiPathIsNotFoundAsJsonRatherThanTheApp()
    {
        using var response = await this.client.GetAsync(new Uri("/api/nope", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"), "the API never answers with the app's HTML");
        }
    }

    [Test]
    public async Task AnApiResponseIsCompressedWhenTheClientAcceptsIt()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/api/nope", UriKind.Relative));

        request.Headers.AcceptEncoding.ParseAdd("br, gzip");

        using var response = await this.client.SendAsync(request);

        Assert.That(response.Content.Headers.ContentEncoding, Is.EqualTo(["br"]), "JSON of the API goes compressed, Brotli first");
    }

    [Test]
    public void ARequestBodyIsLimitedTo64KilobytesUnlessItsActionRaisesIt()
    {
        var kestrel = this.host.Services.GetRequiredService<IOptions<KestrelServerOptions>>().Value;

        Assert.That(kestrel.Limits.MaxRequestBodySize, Is.EqualTo(64 * 1024));
    }

    [Test]
    public void AnOutgoingRequestCarriesNoTraceContext()
    {
        using var activity = new Activity("outgoing").SetIdFormat(ActivityIdFormat.W3C).Start();
        var headers = new List<string>();

        DistributedContextPropagator.Current.Inject(activity, carrier: null, (_, name, _) => headers.Add(name));

        Assert.That(headers, Is.Empty, "a source never learns the trace that links the requests of one run");
    }

    [Test]
    public async Task TheLivenessProbeAnswers()
    {
        using var response = await this.client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task TheVersionIsAnsweredToASignedOutCaller()
    {
        var version = await this.client.GetFromJsonAsync<VersionItem>(new Uri("/version", UriKind.Relative));

        Assert.That(version?.Version, Is.EqualTo("0.0.0"), "a build without a version is 0.0.0");
    }

    [Test]
    public async Task TheReadinessProbeChecksTheDatabase()
    {
        using var response = await this.client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        var body = await response.Content.ReadAsStringAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Does.Contain("\"database\""), "readiness runs the database check");
        }
    }

    [Test]
    public async Task EveryResponseCarriesTheSecurityHeaders()
    {
        using var response = await this.client.GetAsync(new Uri("/api/nope", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Header(response, "Content-Security-Policy"), Does.Contain("default-src 'none'").And.Contain("frame-ancestors 'none'"));
            Assert.That(Header(response, "X-Content-Type-Options"), Is.EqualTo("nosniff"));
            Assert.That(Header(response, "X-Frame-Options"), Is.EqualTo("DENY"));
            Assert.That(Header(response, "Referrer-Policy"), Is.EqualTo("no-referrer"));
            Assert.That(Header(response, "Cross-Origin-Opener-Policy"), Is.EqualTo("same-origin"));
            Assert.That(Header(response, "Cross-Origin-Resource-Policy"), Is.EqualTo("same-origin"));
            Assert.That(Header(response, "Permissions-Policy"), Does.Contain("camera=()"));
        }
    }

    [Test]
    public async Task NoResponseMayBeIndexed()
    {
        using var api = await this.client.GetAsync(new Uri("/api/nope", UriKind.Relative));
        using var app = await this.client.GetAsync(new Uri("/", UriKind.Relative));
        using var probe = await this.client.GetAsync(new Uri("/health/live", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Header(api, "X-Robots-Tag"), Is.EqualTo("noindex, nofollow"), "an error response is kept out of search too");
            Assert.That(Header(app, "X-Robots-Tag"), Is.EqualTo("noindex, nofollow"));
            Assert.That(Header(probe, "X-Robots-Tag"), Is.EqualTo("noindex, nofollow"));
        }
    }

    [Test]
    public async Task OnlyApiResponsesAreKeptOutOfEveryCache()
    {
        using var api = await this.client.GetAsync(new Uri("/api/nope", UriKind.Relative));
        using var app = await this.client.GetAsync(new Uri("/", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Header(api, "Cache-Control"), Is.EqualTo("no-store"), "an API answer never reaches a cache");
            Assert.That(Header(app, "Cache-Control") ?? "", Does.Not.Contain("no-store"), "the app's files keep their caching");
        }
    }

    private static string? Header(HttpResponseMessage response, string name)
    {
        return response.Headers.TryGetValues(name, out var values) ? string.Join(", ", values) : null;
    }

    [Test]
    public async Task ABehindTheProxyHostWithoutTheProxyRangeDoesNotStart()
    {
        var connectionString = await TestDatabase.CreateMigratedDatabase("host_proxy");
        await using var unguarded = new EvilStockHost(
            connectionString,
            overrides: new Dictionary<string, string?>(StringComparer.Ordinal) { ["EvilBrains:EvilStock:Hosting:BehindReverseProxy"] = "true" });

        Assert.That(unguarded.CreateClient, Throws.InstanceOf<OptionsValidationException>(), "without a range any caller could name its own address");
    }

    [Test]
    public async Task OnlyTheProxyNamesTheClientAndOnlyByTheLastForwardedEntry()
    {
        var connectionString = await TestDatabase.CreateMigratedDatabase("host_forwarded");
        await using var proxied = new EvilStockHost(
            connectionString,
            overrides: new Dictionary<string, string?>(StringComparer.Ordinal)
            {
                ["EvilBrains:EvilStock:Hosting:BehindReverseProxy"] = "true",
                ["EvilBrains:EvilStock:Hosting:KnownProxyNetworks:0"] = "10.1.0.0/16",
            });

        var viaProxy = await Send(proxied, IPAddress.Parse("10.1.2.3"));
        var direct = await Send(proxied, IPAddress.Parse("192.0.2.9"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(viaProxy.Connection.RemoteIpAddress, Is.EqualTo(IPAddress.Parse("198.51.100.7")), "the proxy appends the address it saw; earlier entries come from the caller");
            Assert.That(viaProxy.Request.Scheme, Is.EqualTo("https"));
            Assert.That(direct.Connection.RemoteIpAddress, Is.EqualTo(IPAddress.Parse("192.0.2.9")), "a caller outside the proxy range names no address");
            Assert.That(direct.Request.Scheme, Is.EqualTo("http"));
        }
    }

    private static async Task<HttpContext> Send(EvilStockHost host, IPAddress from)
    {
        return await host.Server.SendAsync(
            context =>
            {
                context.Connection.RemoteIpAddress = from;
                context.Request.Method = HttpMethods.Get;
                context.Request.Path = "/health/live";
                context.Request.Headers["X-Forwarded-For"] = "203.0.113.5, 198.51.100.7";
                context.Request.Headers["X-Forwarded-Proto"] = "https";
            });
    }
}
