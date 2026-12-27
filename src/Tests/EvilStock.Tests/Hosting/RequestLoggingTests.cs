using System.Net;
using EvilBrains.EvilStock.Host;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace EvilBrains.EvilStock.Tests.Hosting;

public class RequestLoggingTests
{
    [Test]
    public void OnlyApiRequestsAndServerErrorsAreLogged()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(RequestLoggingMiddleware.Level("/api/tags", StatusCodes.Status200OK), Is.EqualTo(LogLevel.Information));
            Assert.That(RequestLoggingMiddleware.Level("/api/tags", StatusCodes.Status404NotFound), Is.EqualTo(LogLevel.Warning), "a client error is a warning");
            Assert.That(RequestLoggingMiddleware.Level("/apiary", StatusCodes.Status200OK), Is.EqualTo(LogLevel.None), "a path matches on segment boundaries");
            Assert.That(RequestLoggingMiddleware.Level("/health/ready", StatusCodes.Status200OK), Is.EqualTo(LogLevel.None), "a health probe");
            Assert.That(RequestLoggingMiddleware.Level("/health/ready", StatusCodes.Status503ServiceUnavailable), Is.EqualTo(LogLevel.Error), "a server error is logged wherever it happens");
        }
    }

    [Test]
    public async Task AnApiRequestIsLoggedWithItsStatusRouteValuesAndUser()
    {
        var connectionString = await TestDatabase.CreateDatabase("request-logging");
        await using var host = new EvilStockHost(connectionString, collectLogs: true);

        var tagId = Guid.NewGuid();
        using var client = await host.CreateSignedInClient();
        using var response = await client.DeleteAsync(new Uri($"/api/tags/{tagId}", UriKind.Relative));
        using var probe = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        var collector = host.Services.GetRequiredService<FakeLogCollector>();
        var requests = collector
            .GetSnapshot()
            .Where(static record => string.Equals(record.Category, typeof(RequestLoggingMiddleware).FullName, StringComparison.Ordinal))
            .ToList();
        var delete = requests.Single(static record => string.Equals(record.GetStructuredStateValue("Method"), "DELETE", StringComparison.Ordinal));
        var scope = ScopeOf(delete);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(delete.Level, Is.EqualTo(LogLevel.Warning), "a client error is a warning");
            Assert.That(delete.GetStructuredStateValue("Route"), Is.EqualTo("api/tags/{tagId:guid}"));
            Assert.That(delete.GetStructuredStateValue("StatusCode"), Is.EqualTo("404"));
            Assert.That(scope["TagId"]?.ToString(), Is.EqualTo(tagId.ToString()), "the route values travel with the entry");
            Assert.That(scope["UserId"], Is.Not.Null, "the entry names the signed-in user");
            Assert.That(requests.Count(static record => record.Message.Contains("health", StringComparison.OrdinalIgnoreCase)), Is.Zero, "only API requests are logged");
        }
    }

    [Test]
    public async Task ControlCharactersInThePathStayOutOfTheEntry()
    {
        var connectionString = await TestDatabase.CreateDatabase("request-logging-line-break");
        await using var host = new EvilStockHost(connectionString, collectLogs: true);

        using var client = host.CreateClient();
        using var response = await client.GetAsync(new Uri("/api/missing%0D%0Aforged%1B%5B1Eentry", UriKind.Relative));

        var entry = host.Services.GetRequiredService<FakeLogCollector>()
            .GetSnapshot()
            .Single(static record => string.Equals(record.Category, typeof(RequestLoggingMiddleware).FullName, StringComparison.Ordinal));

        Assert.That(ScopeOf(entry)["Path"], Is.EqualTo("missing forged [1Eentry"), "a caller cannot forge a log entry");
    }

    private static Dictionary<string, object?> ScopeOf(FakeLogRecord record)
    {
        return record.Scopes
            .OfType<IEnumerable<KeyValuePair<string, object?>>>()
            .SelectMany(static properties => properties)
            .ToDictionary(StringComparer.Ordinal);
    }
}
