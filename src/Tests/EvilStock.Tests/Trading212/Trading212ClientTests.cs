using System.Net;
using System.Text;
using EvilBrains.EvilStock.Business;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Tests.Prices;
using EvilBrains.EvilStock.Tests.SourceKeys;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212ClientTests
{
    private const string EmptyPage = """{"items":[],"nextPagePath":null}""";

    private FakeHandler handler = null!;

    private FixedClock clock = null!;

    [SetUp]
    public void CreateHandler()
    {
        this.handler = new FakeHandler();
        this.clock = new FixedClock(new DateTimeOffset(2026, 3, 10, 12, 0, 0, TimeSpan.Zero));
    }

    [TearDown]
    public void DisposeHandler()
    {
        this.handler.Dispose();
    }

    [Test]
    public async Task ARequestCarriesTheKeyAndAPageFollowsItsNextPath()
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<ITrading212Client>();

        this.handler.Responses.Enqueue(FakeHandler.Json("""{"items":[],"nextPagePath":"/api/v0/equity/history/orders?cursor=5&limit=50"}"""));
        this.handler.Responses.Enqueue(FakeHandler.Json(EmptyPage));

        var first = await client.GetHistoryPage("orders", nextPagePath: null, CancellationToken.None);
        await client.GetHistoryPage("orders", first.NextPagePath, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                this.handler.Requests.Select(static request => request.RequestUri!.PathAndQuery),
                Is.EqualTo(["/api/v0/equity/history/orders?limit=50", "/api/v0/equity/history/orders?cursor=5&limit=50"]));
            Assert.That(this.handler.Requests.Select(static request => request.RequestUri!.Host), Is.All.EqualTo("demo.trading212.com"));
            Assert.That(this.handler.Requests[0].Headers.Authorization?.ToString(), Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("key:secret"))));
            Assert.That(this.handler.Requests.Select(static request => request.Method), Is.All.EqualTo(HttpMethod.Get));
        }
    }

    [Test]
    public async Task ACheckSendsTheGivenKeyAndARefusalIsNoError()
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<ITrading212Client>();

        this.handler.Responses.Enqueue(FakeHandler.Json("{}", HttpStatusCode.Unauthorized));
        this.handler.Responses.Enqueue(FakeHandler.Json("{}"));

        var refused = await client.CheckKey(new SourceSecret { ApiKey = "other", ApiSecret = "pair" }, CancellationToken.None);
        var accepted = await client.CheckKey(new SourceSecret { ApiKey = "other", ApiSecret = "pair" }, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((refused, accepted), Is.EqualTo((false, true)));
            Assert.That(this.handler.Requests[0].Headers.Authorization?.ToString(), Is.EqualTo("Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes("other:pair"))), "a check carries the key it checks, not the saved one");
        }
    }

    [TestCase("https://example.com/api/v0/equity/history/orders?cursor=5")]
    [TestCase("//example.com/api/v0/equity/history/orders?cursor=5")]
    [TestCase("/api/v0/equity/history/dividends?cursor=5")]
    [TestCase("/api/v0/equity/history/orders/../../orders?cursor=5")]
    public async Task ANextPathOutsideTheSameHistoryIsRefusedUnsent(string nextPagePath)
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<ITrading212Client>();

        Assert.That(async () => await client.GetHistoryPage("orders", nextPagePath, CancellationToken.None), Throws.InstanceOf<FormatException>());
        Assert.That(this.handler.Requests, Is.Empty);
    }

    [Test]
    public async Task APageOfMoreItemsThanAskedForIsReadWhole()
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<ITrading212Client>();
        var items = string.Join(',', Enumerable.Repeat("{}", 51));

        this.handler.Responses.Enqueue(FakeHandler.Json($$"""{"items":[{{items}}],"nextPagePath":null}"""));

        var page = await client.GetHistoryPage("orders", nextPagePath: null, CancellationToken.None);

        Assert.That(page.Items, Has.Count.EqualTo(51), "Trading 212 may answer with more items than the limit");
    }

    [Test]
    public async Task AnAnswer429IsTriedOnceMore()
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<ITrading212Client>();
        var limited = FakeHandler.Json("{}", HttpStatusCode.TooManyRequests);

        limited.Headers.Add("x-ratelimit-reset", this.clock.Now.AddSeconds(-1).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        this.handler.Responses.Enqueue(limited);
        this.handler.Responses.Enqueue(FakeHandler.Json("""{"currency":"CZK","cash":{"availableToTrade":1,"reservedForOrders":0,"inPies":0}}"""));

        var summary = await client.GetSummary(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.Currency, Is.EqualTo("CZK"));
            Assert.That(this.handler.Requests, Has.Count.EqualTo(2));
        }
    }

    [Test]
    public async Task ALimitResettingTooLateFailsTheNextCallUnsent()
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<ITrading212Client>();
        var exhausted = FakeHandler.Json("[]");

        exhausted.Headers.Add("x-ratelimit-remaining", "0");
        exhausted.Headers.Add("x-ratelimit-reset", this.clock.Now.AddMinutes(10).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        this.handler.Responses.Enqueue(exhausted);

        await client.ListPositions(CancellationToken.None);

        Assert.That(async () => await client.ListPositions(CancellationToken.None), Throws.InstanceOf<HttpRequestException>());
        Assert.That(this.handler.Requests, Has.Count.EqualTo(1));
    }

    private ServiceProvider CreateProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>(StringComparer.Ordinal) { [$"{Trading212Options.Section}:BaseUrl"] = "https://demo.trading212.com/" })
            .Build();

        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddSingleton<TimeProvider>(this.clock);
        services.AddEvilStockBusiness();
        services.AddScoped<ISourceKeyStore>(static _ => FakeSourceKeyStore.With(KeySource.Trading212, "key", "secret"));
        services
            .AddHttpClient(nameof(ITrading212Client))
            .ConfigurePrimaryHttpMessageHandler(() => this.handler);

        return services.BuildServiceProvider();
    }
}
