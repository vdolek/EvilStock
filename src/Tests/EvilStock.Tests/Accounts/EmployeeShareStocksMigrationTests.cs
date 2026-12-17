using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Accounts;

public class EmployeeShareStocksMigrationTests
{
    private const string Previous = "20261217105806_AssetNames";

    [Test]
    public async Task TheMigrationDeletesTheEmptyEmployeeSharesAccounts()
    {
        var connectionString = await TestDatabase.CreateDatabase("employee_share_stocks");

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync(Previous);
            await AddAccount(context, Platform.EmployeeShares, "Shares");
            await AddAccount(context, Platform.Portu, "Main");

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);

        Assert.That(await check.Accounts.Select(static account => account.Platform).ToListAsync(), Is.EqualTo([Platform.Portu]));
    }

    private static async Task<Guid> AddAccount(DbContext context, Platform platform, string name)
    {
        var accountId = Guid.CreateVersion7();

        // The schema of the previous migration lacks the stock of an account.
        await context.Database.ExecuteSqlAsync($"""INSERT INTO "Accounts" ("Id", "Platform", "Name") VALUES ({accountId}, {(int)platform}, {name})""");

        return accountId;
    }
}
