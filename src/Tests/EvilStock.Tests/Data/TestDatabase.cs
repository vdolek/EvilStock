using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Interceptors;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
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
        await AddDefaultUser(context);

        return connectionString;
    }

    /// <summary>
    /// The default user's row, in SQL so a database on an earlier migration takes it too.
    /// </summary>
    public static async Task AddDefaultUser(DbContext context)
    {
        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Users" ("Id", "Email", "PasswordHash") VALUES ({TestUserContext.DefaultUserId}, 'user@example.com', 'unused')""");
    }

    /// <summary>
    /// Another user's row, so their rows meet their foreign keys.
    /// </summary>
    public static async Task AddUser(string connectionString, Guid userId, string email)
    {
        await using var context = CreateContext(connectionString);

        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Users" ("Id", "Email", "PasswordHash") VALUES ({userId}, {email}, 'unused')""");
    }

    /// <summary>
    /// Acts as the default user unless another context is given.
    /// </summary>
    public static ApplicationDbContext CreateContext(string connectionString, IUserContext? userContext = null)
    {
        var user = userContext ?? TestUserContext.Default();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseNpgsql(connectionString, static npgsql => npgsql.UseEvilStockMigrations())
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking)
            .AddInterceptors(new UserWriteInterceptor(user))
            .Options;

        return new ApplicationDbContext(options, user);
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
