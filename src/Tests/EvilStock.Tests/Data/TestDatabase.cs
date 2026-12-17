using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using Testcontainers.PostgreSql;

namespace EvilBrains.EvilStock.Tests.Data;

/// <summary>
/// One PostgreSQL container per run; a fixture takes a database of its own. A machine without Docker
/// fails and names what is missing rather than skipping.
/// </summary>
internal static class TestDatabase
{
    // One slug per run names the container, so runs side by side never meet.
    private static readonly string Slug = Guid.NewGuid()
        .ToString("N")[..8];

    private static readonly Lazy<Task<string>> Server = new(Start);

    private static PostgreSqlContainer? container;

    public static async Task<string> CreateDatabase(string name)
    {
        var server = await Server.Value;

        await using var connection = new NpgsqlConnection(server);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await command.ExecuteNonQueryAsync();

        return new NpgsqlConnectionStringBuilder(server) { Database = name }.ConnectionString;
    }

    public static async Task<string> CreateMigratedDatabase(string name)
    {
        var connectionString = await CreateDatabase(name);

        await using var context = CreateContext(connectionString);
        await context.Database.MigrateAsync();

        return connectionString;
    }

    public static ApplicationDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString, static npgsql => npgsql.UseEvilStockMigrations())
            .ConfigureWarnings(IgnoreServiceProviderCount)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>
    /// The enum mapping gives every connection string, so every test database, services of its own.
    /// </summary>
    public static void IgnoreServiceProviderCount(WarningsConfigurationBuilder warnings)
    {
        warnings.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning);
    }

    public static async Task Remove()
    {
        if (container is not null)
            await container.DisposeAsync();
    }

    private static async Task<string> Start()
    {
        container = new PostgreSqlBuilder("postgres:18-alpine")
            .WithName($"evilstock-test-db-{Slug}")
            // Every test database keeps a connection pool of its own for the run.
            .WithCommand("-c", "max_connections=1000")
            .Build();

        try
        {
            await container.StartAsync();
        }
        catch (Exception exception)
        {
            Assert.Fail($"the database tests run against PostgreSQL that Testcontainers starts in Docker; the container did not start: {exception.Message}");
        }

        return container.GetConnectionString();
    }
}
