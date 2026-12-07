using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Data;

internal sealed class DatabaseMigrator(ApplicationDbContext dbContext, IOptions<DatabaseOptions> options, ILogger<DatabaseMigrator> logger) : IDatabaseMigrator
{
    public async Task Migrate(CancellationToken token)
    {
        var schema = options.Value.Schema;

        var schemaExists = await dbContext.Database
            .SqlQuery<bool>($"SELECT EXISTS (SELECT 1 FROM pg_namespace WHERE nspname = {schema}) AS \"Value\"")
            .SingleAsync(token);

        if (!schemaExists)
            throw new InvalidOperationException($"The database schema \"{schema}\" does not exist; an administrator creates it before the first start.");

        var pendingMigrations = (await dbContext.Database.GetPendingMigrationsAsync(token))
            .ToList();

        if (pendingMigrations.Count == 0)
        {
            logger.LogInformation("Database schema is up to date");
            return;
        }

        logger.LogInformation(
            "Applying {PendingMigrationCount} pending database migrations: {PendingMigrations}",
            pendingMigrations.Count,
            string.Join(", ", pendingMigrations));

        // EF Core's migration lock serialises replicas that start together.
        await dbContext.Database.MigrateAsync(token);

        logger.LogInformation("Applied {PendingMigrationCount} database migrations", pendingMigrations.Count);
    }
}
