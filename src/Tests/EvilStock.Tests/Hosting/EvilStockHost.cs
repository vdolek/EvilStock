using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace EvilBrains.EvilStock.Tests.Hosting;

/// <summary>
/// The whole host in the Testing environment against a test database; settings travel as a configuration
/// source of this factory, so hosts side by side do not leak.
/// </summary>
internal sealed class EvilStockHost(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["EvilBrains:EvilStock:ConnectionString"] = connectionString,
            ["EvilBrains:EvilStock:Hosting:HttpsRedirection"] = "false",
        };

        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(settings));
    }
}
