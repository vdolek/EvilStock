using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Data.Migrations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace EvilBrains.EvilStock.Tests.Data;

public class MigrationTests
{
    [Test]
    public async Task TheMigrationsApplyToAnEmptyDatabase()
    {
        var connectionString = await TestDatabase.CreateDatabase("migrations");

        await using var context = TestDatabase.CreateContext(connectionString);
        await context.Database.MigrateAsync();

        var applied = await context.Database.GetAppliedMigrationsAsync();

        Assert.That(applied, Is.EqualTo(context.Database.GetMigrations()), "every migration applies, in order");
    }

    [Test]
    public async Task TheIdempotentScriptAppliesToAnEmptyDatabaseAndAgain()
    {
        var connectionString = await TestDatabase.CreateDatabase("migrations_script");

        await using var context = TestDatabase.CreateContext(connectionString);
        var script = context.GetService<IMigrator>()
            .GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        for (var run = 0; run < 2; run++)
        {
            await using var command = new NpgsqlCommand(script, connection);
            await command.ExecuteNonQueryAsync();
        }

        var applied = await context.Database.GetAppliedMigrationsAsync();

        Assert.That(applied, Is.EqualTo(context.Database.GetMigrations()), "the script applies every migration once, in order");
    }

    [Test]
    public async Task ExistingRunsAreOrderedByTheirStart()
    {
        var connectionString = await TestDatabase.CreateDatabase("migrations_run_sequence");

        await using var context = TestDatabase.CreateContext(connectionString);
        var migrator = context.GetService<IMigrator>();

        await migrator.MigrateAsync("RemoveGreetings");

        // Stored in the reverse order of their start.
        foreach (var hour in new[] { 10, 9, 8 })
        {
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "ImportRuns" ("Id", "Source", "Started", "Finished", "Outcome", "NewRows") VALUES ({Guid.CreateVersion7()}, 1, {new DateTime(2026, 12, 1, hour, 0, 0, DateTimeKind.Utc)}, {new DateTime(2026, 12, 1, hour, 0, 0, DateTimeKind.Utc)}, 1, 0)""");
        }

        await TestDatabase.AddDefaultUser(context);
        await migrator.MigrateAsync();

        context.ImportRuns.Add(new ImportRun { Source = DataSource.Cnb, Started = new DateTime(2026, 12, 1, 7, 0, 0, DateTimeKind.Utc), Finished = new DateTime(2026, 12, 1, 7, 0, 0, DateTimeKind.Utc) });
        await context.SaveChangesAsync();

        var hours = await context.ImportRuns
            .OrderBy(static run => run.Sequence)
            .Select(static run => run.Started.Hour)
            .ToListAsync();

        Assert.That(hours, Is.EqualTo([8, 9, 10, 7]), "existing runs follow their start and a new run comes after them");
    }

    [Test]
    public void TheModelHasNoPendingChanges()
    {
        using var context = new ApplicationDbContextFactory().CreateDbContext([]);

        Assert.That(context.Database.HasPendingModelChanges(), Is.False, "the model changed without a migration");
    }
}
