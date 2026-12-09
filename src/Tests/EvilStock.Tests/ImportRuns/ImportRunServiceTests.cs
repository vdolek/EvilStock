using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.ImportRuns;

public class ImportRunServiceTests
{
    [Test]
    public async Task TheListHoldsTheTwentyLatestRunsNewestFirst()
    {
        var connectionString = await TestDatabase.CreateMigratedDatabase("import_runs");
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            var account = new Account { Platform = Platform.Portu, Name = "Classic" };

            context.ImportRuns.AddRange(Enumerable.Range(0, 22).Select(hour => new ImportRun
            {
                Source = hour % 2 == 0 ? DataSource.Cnb : DataSource.Portu,
                Account = hour % 2 == 0 ? null : account,
                Started = start.AddHours(hour),
                Finished = start.AddHours(hour),
                Outcome = ImportOutcome.SucceededWithWarnings,
                Warnings = "First\nSecond",
            }));

            await context.SaveChangesAsync();
        }

        await using var reading = TestDatabase.CreateContext(connectionString);
        var runs = await new ImportRunService(reading).ListImportRuns(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(runs, Has.Count.EqualTo(20));
            Assert.That(runs[0].Started, Is.EqualTo(start.AddHours(21)));
            Assert.That(runs[^1].Started, Is.EqualTo(start.AddHours(2)));
            Assert.That(runs[0].AccountName, Is.EqualTo("Classic"));
            Assert.That(runs[0].Warnings, Is.EqualTo(["First", "Second"]), "a warning is a line");
        }
    }
}
