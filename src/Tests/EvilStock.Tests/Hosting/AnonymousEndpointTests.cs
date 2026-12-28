using EvilBrains.EvilStock.Tests.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticAssets;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilStock.Tests.Hosting;

public class AnonymousEndpointTests
{
    [Test]
    public async Task OnlyTheListedEndpointsAreAnonymous()
    {
        var connectionString = await TestDatabase.CreateDatabase("anonymous-endpoints");
        await using var host = new EvilStockHost(connectionString);

        // The frontend's files, anonymous for the sign-in page, depend on whether it has been built.
        var anonymous = host.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(static endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Where(static endpoint => endpoint.Metadata.GetMetadata<StaticAssetDescriptor>() is null)
            .SelectMany(static endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["*"])
                .Select(method => $"{method} {endpoint.RoutePattern.RawText}"))
            .Distinct(StringComparer.Ordinal);

        string[] allowed =
        [
            "POST api/auth/login",
            "POST api/auth/refresh",
            "POST api/auth/logout",
            "* /health/live",
            "* /health/ready",
            "GET /version",
            "* /api/{**path}",
        ];

        Assert.That(anonymous, Is.EquivalentTo(allowed), "every other endpoint requires a signed-in user; extending the anonymous list is an owner decision");
    }
}
