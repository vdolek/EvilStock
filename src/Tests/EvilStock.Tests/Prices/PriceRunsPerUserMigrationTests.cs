using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceRunsPerUserMigrationTests
{
    [Test]
    public async Task EveryUserGetsACopyOfASharedPriceRun()
    {
        var connectionString = await TestDatabase.CreateDatabase("price_runs_per_user");
        var started = new DateTime(2026, 3, 10, 8, 0, 0, DateTimeKind.Utc);
        var otherId = Guid.CreateVersion7();
        var other = new TestUserContext(otherId);

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261221162240_UserData");
            await TestDatabase.AddDefaultUser(context);
            await context.Database.ExecuteSqlAsync($"""INSERT INTO "Users" ("Id", "Email", "PasswordHash") VALUES ({otherId}, 'other@example.com', 'unused')""");
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "ImportRuns" ("Id", "UserId", "Source", "Started", "Finished", "Outcome", "NewRows", "Warnings") VALUES ({Guid.CreateVersion7()}, NULL, 'Yahoo', {started}, {started}, 'SucceededWithWarnings', 3, 'X: HttpRequestException')""");

            await context.Database.MigrateAsync();
        }

        await using var own = TestDatabase.CreateContext(connectionString);
        await using var others = TestDatabase.CreateContext(connectionString, other);

        var ownRuns = await own.ImportRuns.Select(static run => new { run.Source, run.NewRows, run.Warnings }).ToListAsync();
        var otherRuns = await others.ImportRuns.Select(static run => new { run.Source, run.NewRows, run.Warnings }).ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ownRuns, Is.EqualTo([new { Source = DataSource.Yahoo, NewRows = 3, Warnings = (string?)"X: HttpRequestException" }]));
            Assert.That(otherRuns, Is.EqualTo(ownRuns), "every user gets the same copy");
        }
    }
}
