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
    public async Task TheMigrationGivesTheCashMovesOfAPieTheRecordOfTheirTrade()
    {
        var connectionString = await TestDatabase.CreateDatabase("trading212_cash_records");
        var day = new DateOnly(2026, 3, 10);
        var run = new ImportRun { Source = DataSource.Trading212, Started = DateTime.UtcNow, Finished = DateTime.UtcNow, Outcome = ImportOutcome.Succeeded };
        var record = new RawRecord { ImportRun = run, Line = 1, Content = "{}" };
        var invest = new Account { Platform = Platform.Trading212, Name = "Invest" };
        var pie = new Portfolio { Account = invest, Name = "Growth" };
        var outside = new Portfolio { Account = invest, Name = "Mimo Pies" };
        var other = new Portfolio { Account = new Account { Platform = Platform.Portu, Name = "Classic" }, Name = "Main" };

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261214230814_Tags");

            context.Transactions.AddRange(
                new Transaction { Portfolio = pie, Day = day, Kind = TransactionKind.Buy, DedupeKey = "order:11", RawRecord = record },
                new Transaction { Portfolio = outside, Day = day, Kind = TransactionKind.TransferOut, DedupeKey = "order:11:cash:7" },
                new Transaction { Portfolio = pie, Day = day, Kind = TransactionKind.TransferIn, DedupeKey = "order:11:cash:7" },
                new Transaction { Portfolio = pie, Day = day, Kind = TransactionKind.StockSplit, DedupeKey = "split:AAA_US_EQ:2026-03-10" },
                new Transaction { Portfolio = other, Day = day, Kind = TransactionKind.Deposit, DedupeKey = "order:11:cash:8" });
            await context.SaveChangesAsync();

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);
        var linked = await check.Transactions
            .Where(static transaction => transaction.RawRecordId != null)
            .Select(static transaction => transaction.Kind)
            .OrderBy(static kind => kind)
            .ToListAsync();

        Assert.That(linked, Is.EqualTo([TransactionKind.Buy, TransactionKind.TransferOut, TransactionKind.TransferIn]).AsCollection, "only the cash moves of a Trading 212 trade get its record");
    }
}
