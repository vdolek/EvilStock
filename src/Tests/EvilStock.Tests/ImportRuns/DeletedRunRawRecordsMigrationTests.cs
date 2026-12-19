using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.ImportRuns;

public class DeletedRunRawRecordsMigrationTests
{
    [Test]
    public async Task TheMigrationDropsOnlyTheRowsOfDeletedRuns()
    {
        var connectionString = await TestDatabase.CreateDatabase("deleted_run_raw_records");
        var started = new DateTime(2026, 3, 10, 8, 0, 0, DateTimeKind.Utc);
        var kept = new ImportRun { Source = DataSource.Portu, Started = started, Finished = started, Outcome = ImportOutcome.Succeeded };
        var deleted = kept with { Id = Guid.CreateVersion7(), Deleted = started.AddDays(1) };

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261219031121_AssetShownSymbol");

            context.RawRecords.AddRange(
                new RawRecord { ImportRun = kept, Line = 2, Content = "{}" },
                new RawRecord { ImportRun = deleted, Line = 2, Content = "{}" });
            await context.SaveChangesAsync();

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);

        Assert.That(await check.RawRecords.Select(static record => record.ImportRunId).ToListAsync(), Is.EqualTo([kept.Id]));
    }
}
