using EvilBrains.EvilStock.Data.Migrations;
using Microsoft.EntityFrameworkCore;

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
        var greetings = await context.Greetings.CountAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(applied, Is.EqualTo(context.Database.GetMigrations()), "every migration applies, in order");
            Assert.That(greetings, Is.Zero);
        }
    }

    [Test]
    public void TheModelHasNoPendingChanges()
    {
        using var context = new ApplicationDbContextFactory().CreateDbContext([]);

        Assert.That(context.Database.HasPendingModelChanges(), Is.False, "the model changed without a migration");
    }
}
