using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212CashRecordsMigrationTests
{
    private const string Empty = "{}";

    [Test]
    public async Task TheMigrationGivesTheCashMovesOfAPieTheRecordOfTheirTradeAndASplitOneInItsDownload()
    {
        var connectionString = await TestDatabase.CreateDatabase("trading212_cash_records");
        var day = new DateOnly(2026, 3, 10);
        var investId = Guid.CreateVersion7();
        var classicId = Guid.CreateVersion7();
        var started = DateTime.UtcNow.AddMinutes(-1);
        var runId = Guid.CreateVersion7();
        var recordId = Guid.CreateVersion7();
        var pieId = Guid.CreateVersion7();
        var outsideId = Guid.CreateVersion7();
        var otherId = Guid.CreateVersion7();

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261214230814_Tags");

            // The schema of that migration lacks columns the current model of an account has.
            // The enums of that migration are numbers: Platform Portu 1, Trading212 2; DataSource Trading212 4; ImportOutcome Succeeded 1.
            await context.Database.ExecuteSqlAsync($"""INSERT INTO "Accounts" ("Id", "Platform", "Name") VALUES ({investId}, 2, 'Invest'), ({classicId}, 1, 'Classic')""");
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "ImportRuns" ("Id", "Source", "AccountId", "Started", "Finished", "Outcome", "NewRows") VALUES ({runId}, 4, {investId}, {started}, {started}, 1, 2)""");

            await context.Database.ExecuteSqlAsync($"""INSERT INTO "RawRecords" ("Id", "ImportRunId", "Line", "Content") VALUES ({recordId}, {runId}, 1, {Empty}::jsonb)""");
            await context.Database.ExecuteSqlAsync(
                $"""INSERT INTO "Portfolios" ("Id", "AccountId", "Name") VALUES ({pieId}, {investId}, 'Growth'), ({outsideId}, {investId}, 'Mimo Pies'), ({otherId}, {classicId}, 'Main')""");

            // The schema of that migration lacks columns the current model of a transaction has.
            // TransactionKind of that migration: Deposit 1, Buy 3, TransferOut 9, TransferIn 10, StockSplit 12.
            await AddTransaction(context, pieId, day, 3, "order:11", recordId);
            await AddTransaction(context, outsideId, day, 9, "order:11:cash:7");
            await AddTransaction(context, pieId, day, 10, "order:11:cash:7");
            await AddTransaction(context, pieId, day, 12, "split:AAA_US_EQ:2026-03-10");
            await AddTransaction(context, otherId, day, 1, "order:11:cash:8");
            await TestDatabase.AddDefaultUser(context);

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);
        var linked = await check.Transactions
            .Where(static transaction => transaction.RawRecordId != null)
            .Select(static transaction => transaction.Kind)
            .OrderBy(static kind => kind)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                linked,
                Is.EqualTo([TransactionKind.Buy, TransactionKind.TransferOut, TransactionKind.TransferIn, TransactionKind.StockSplit]).AsCollection,
                "the cash moves and the split of Trading 212 get a record, the lookalike of Portu does not");
            Assert.That(await check.RawRecords.CountAsync(), Is.EqualTo(2), "the split gets a record of its own");
        }
    }

    private static async Task AddTransaction(ApplicationDbContext context, Guid portfolioId, DateOnly day, int kind, string dedupeKey, Guid? rawRecordId = null)
    {
        await context.Database.ExecuteSqlAsync(
            $"""INSERT INTO "Transactions" ("Id", "PortfolioId", "Day", "Kind", "DedupeKey", "Confirmed", "RawRecordId") VALUES ({Guid.CreateVersion7()}, {portfolioId}, {day}, {kind}, {dedupeKey}, false, {rawRecordId})""");
    }
}
