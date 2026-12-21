using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.ImportRuns;

public class DeletedRunRawRecordsMigrationTests
{
    private const string Empty = "{}";

    [Test]
    public async Task TheMigrationDropsOnlyTheRowsOfDeletedRuns()
    {
        var connectionString = await TestDatabase.CreateDatabase("deleted_run_raw_records");
        var started = new DateTime(2026, 3, 10, 8, 0, 0, DateTimeKind.Utc);
        var keptId = Guid.CreateVersion7();
        var deletedId = Guid.CreateVersion7();

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261219031121_AssetShownSymbol");

            // The schema of that migration lacks columns the current model has.
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "ImportRuns" ("Id", "Source", "Started", "Finished", "Outcome", "NewRows", "Deleted") VALUES ({keptId}, 'Portu', {started}, {started}, 'Succeeded', 0, NULL), ({deletedId}, 'Portu', {started}, {started}, 'Succeeded', 0, {started.AddDays(1)})""");
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "RawRecords" ("Id", "ImportRunId", "Line", "Content") VALUES ({Guid.CreateVersion7()}, {keptId}, 2, {Empty}::jsonb), ({Guid.CreateVersion7()}, {deletedId}, 2, {Empty}::jsonb)""");
            await TestDatabase.AddDefaultUser(context);

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);

        Assert.That(await check.RawRecords.Select(static record => record.ImportRunId).ToListAsync(), Is.EqualTo([keptId]));
    }
}
