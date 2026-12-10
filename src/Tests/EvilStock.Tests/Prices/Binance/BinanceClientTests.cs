using System.Net;
using EvilBrains.EvilStock.Business;
using EvilBrains.EvilStock.Business.Prices.Binance;
using EvilBrains.EvilStock.Tests.Trading212;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilStock.Tests.Prices.Binance;

public class BinanceClientTests
{
    private static readonly DateOnly From = new(2024, 1, 1);

    private FakeHandler handler = null!;

    private FixedClock clock = null!;

    [SetUp]
    public void CreateHandler()
    {
        this.handler = new FakeHandler();
        this.clock = new FixedClock(new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
    }

    [TearDown]
    public void DisposeHandler()
    {
        this.handler.Dispose();
    }

    [Test]
    public async Task AFullPageIsFollowedFromTheDayAfterItsLast()
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<IBinanceClient>();

        this.handler.Responses.Enqueue(FakeHandler.Json(Klines(From, 1000)));
        this.handler.Responses.Enqueue(FakeHandler.Json(Klines(From.AddDays(1000), 2)));

        var closes = await client.ListCloses("BTCUSDT", From, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(closes, Has.Count.EqualTo(1002));
            Assert.That(
                this.handler.Requests.Select(static request => request.RequestUri!.Query),
                Is.EqualTo([Query(From), Query(From.AddDays(1000))]));
        }
    }

    [TestCase(429)]
    [TestCase(418)]
    public async Task ALimitIsWaitedOutWithoutAsking(int status)
    {
        await using var provider = this.CreateProvider();
        var client = provider.GetRequiredService<IBinanceClient>();
        var limited = FakeHandler.Json("{}", (HttpStatusCode)status);

        limited.Headers.Add("Retry-After", "120");
        this.handler.Responses.Enqueue(limited);
        this.handler.Responses.Enqueue(FakeHandler.Json(Klines(From, 1)));

        var first = await Catch(async () => await client.ListCloses("BTCUSDT", From, CancellationToken.None));
        var waiting = await Catch(async () => await client.ListCloses("ETHUSDT", From, CancellationToken.None));
        var requestsWhileWaiting = this.handler.Requests.Count;

        this.clock.Now += TimeSpan.FromSeconds(121);

        var closes = await client.ListCloses("ETHUSDT", From, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first?.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(waiting?.StatusCode, Is.EqualTo(HttpStatusCode.TooManyRequests));
            Assert.That(requestsWhileWaiting, Is.EqualTo(1), "nothing is sent before the time Binance named");
            Assert.That(closes, Has.Count.EqualTo(1));
        }
    }

    private static async Task<HttpRequestException?> Catch(Func<Task> call)
    {
        try
        {
            await call();

            return null;
        }
        catch (HttpRequestException exception)
        {
            return exception;
        }
    }

    private static string Query(DateOnly start)
    {
        return string.Create(CultureInfo.InvariantCulture, $"?symbol=BTCUSDT&interval=1d&startTime={Milliseconds(start)}&limit=1000");
    }

    private static long Milliseconds(DateOnly day)
    {
        return new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeMilliseconds();
    }

    private static string Klines(DateOnly from, int count)
    {
        var klines = Enumerable
            .Range(0, count)
            .Select(day => string.Create(CultureInfo.InvariantCulture, $"[{Milliseconds(from.AddDays(day))},\"1\",\"2\",\"1\",\"1.5\",\"10\"]"));

        return $"[{string.Join(',', klines)}]";
    }

    private ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        services.AddSingleton<TimeProvider>(this.clock);
        services.AddEvilStockBusiness();
        services
            .AddHttpClient(nameof(IBinanceClient))
            .ConfigurePrimaryHttpMessageHandler(() => this.handler);

        return services.BuildServiceProvider();
    }
}
