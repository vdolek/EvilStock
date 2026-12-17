using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Tests.Hosting;

/// <summary>
/// The whole host in the Testing environment against a test database; settings travel as a configuration
/// source of this factory, so hosts side by side do not leak.
/// </summary>
internal sealed class EvilStockHost(string connectionString, TimeProvider? clock = null, IReadOnlyDictionary<string, string?>? overrides = null, bool collectLogs = false) : WebApplicationFactory<Program>
{
    public const string SeedEmail = "test@example.com";

    public const string SeedPassword = "testing-password";

    public static readonly Uri Login = new("/api/auth/login", UriKind.Relative);

    /// <summary>
    /// Over HTTPS, so the cookie container sends the <c>Secure</c> auth cookies back.
    /// </summary>
    public HttpClient CreateBrowserClient(bool handleCookies = true)
    {
        return this.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = handleCookies });
    }

    public async Task<HttpClient> CreateSignedInClient(string password = SeedPassword)
    {
        var client = this.CreateBrowserClient();

        using var response = await client.PostAsJsonAsync(Login, new LoginRequest { Email = SeedEmail, Password = password });
        response.EnsureSuccessStatusCode();

        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["EvilBrains:EvilStock:ConnectionString"] = connectionString,
            ["EvilBrains:EvilStock:Hosting:HttpsRedirection"] = "false",
            ["EvilBrains:EvilStock:Auth:Jwt:Key"] = "testing-only-signing-key-0123456789abcdef",
            ["EvilBrains:EvilStock:Auth:Seed:Email"] = SeedEmail,
            ["EvilBrains:EvilStock:Auth:Seed:Password"] = SeedPassword,
        };

        foreach (var (key, value) in overrides ?? new Dictionary<string, string?>(StringComparer.Ordinal))
            settings[key] = value;

        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(settings));
        builder.ConfigureTestServices(static services => services.ConfigureDbContext<ApplicationDbContext>(static options => options.ConfigureWarnings(TestDatabase.IgnoreServiceProviderCount)));

        if (clock is not null)
            builder.ConfigureTestServices(services => services.AddSingleton(clock));

        // Read through FakeLogCollector from the host's services.
        if (collectLogs)
            builder.ConfigureTestServices(static services => services.AddLogging(static logging => logging.AddFakeLogging()));
    }
}
