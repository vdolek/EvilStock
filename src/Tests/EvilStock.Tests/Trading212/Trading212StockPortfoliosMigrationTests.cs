using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212StockPortfoliosMigrationTests
{
    [Test]
    public async Task TheMigrationRenamesOnlyTheCashPortfolioOfTrading212()
    {
        var connectionString = await TestDatabase.CreateDatabase("trading212_cash_portfolio_name");
        var investId = Guid.CreateVersion7();
        var classicId = Guid.CreateVersion7();
        var cashId = Guid.CreateVersion7();
        var pieId = Guid.CreateVersion7();
        var lookalikeId = Guid.CreateVersion7();

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261217191925_EnumTypes");

            // The schema of that migration lacks columns the current model has.
            await context.Database.ExecuteSqlAsync($"""INSERT INTO "Accounts" ("Id", "Platform", "Name") VALUES ({investId}, 'Trading212', 'Invest'), ({classicId}, 'Portu', 'Classic')""");
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "Portfolios" ("Id", "AccountId", "Name", "ExternalId") VALUES ({cashId}, {investId}, 'Mimo Pies', NULL), ({pieId}, {investId}, 'Mimo Pies (7)', '7'), ({lookalikeId}, {classicId}, 'Mimo Pies', NULL)""");
            await TestDatabase.AddDefaultUser(context);

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);
        var names = await check.Portfolios.ToDictionaryAsync(static portfolio => portfolio.Id, static portfolio => portfolio.Name);

        Assert.That(
            new[] { names[cashId], names[pieId], names[lookalikeId] },
            Is.EqualTo(["Hotovost", "Mimo Pies (7)", "Mimo Pies"]),
            "a Pie's portfolio and another platform's keep their names");
    }
}
