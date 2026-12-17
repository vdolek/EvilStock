using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212CashRecordsMigrationTests
{
    [Test]
    public async Task TheMigrationGivesTheCashMovesOfAPieTheRecordOfTheirTradeAndASplitOneInItsDownload()
    {
        var connectionString = await TestDatabase.CreateDatabase("trading212_cash_records");
        var day = new DateOnly(2026, 3, 10);
        var investId = Guid.CreateVersion7();
        var classicId = Guid.CreateVersion7();
        var started = DateTime.UtcNow.AddMinutes(-1);
        var run = new ImportRun { Source = DataSource.Trading212, AccountId = investId, Started = started, Finished = started, Outcome = ImportOutcome.Succeeded, NewRows = 2 };
        var record = new RawRecord { ImportRun = run, Line = 1, Content = "{}" };
        var pie = new Portfolio { AccountId = investId, Name = "Growth" };
        var outside = new Portfolio { AccountId = investId, Name = "Mimo Pies" };
        var other = new Portfolio { AccountId = classicId, Name = "Main" };

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261214230814_Tags");

            // The schema of that migration lacks columns the current model of an account has.
            await context.Database.ExecuteSqlAsync($"""INSERT INTO "Accounts" ("Id", "Platform", "Name") VALUES ({investId}, {(int)Platform.Trading212}, 'Invest'), ({classicId}, {(int)Platform.Portu}, 'Classic')""");

            context.AddRange(record, pie, outside, other);
            await context.SaveChangesAsync();

            // The schema of that migration lacks columns the current model of a transaction has.
            await AddTransaction(context, pie.Id, day, TransactionKind.Buy, "order:11", record.Id);
            await AddTransaction(context, outside.Id, day, TransactionKind.TransferOut, "order:11:cash:7");
            await AddTransaction(context, pie.Id, day, TransactionKind.TransferIn, "order:11:cash:7");
            await AddTransaction(context, pie.Id, day, TransactionKind.StockSplit, "split:AAA_US_EQ:2026-03-10");
            await AddTransaction(context, other.Id, day, TransactionKind.Deposit, "order:11:cash:8");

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

    private static async Task AddTransaction(ApplicationDbContext context, Guid portfolioId, DateOnly day, TransactionKind kind, string dedupeKey, Guid? rawRecordId = null)
    {
        await context.Database.ExecuteSqlAsync(
            $"""INSERT INTO "Transactions" ("Id", "PortfolioId", "Day", "Kind", "DedupeKey", "Confirmed", "RawRecordId") VALUES ({Guid.CreateVersion7()}, {portfolioId}, {day}, {(int)kind}, {dedupeKey}, false, {rawRecordId})""");
    }
}
