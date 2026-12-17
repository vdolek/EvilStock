using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212CashPortfolioNameMigrationTests
{
    [Test]
    public async Task TheMigrationRenamesOnlyTheCashPortfolioOfTrading212()
    {
        var connectionString = await TestDatabase.CreateDatabase("trading212_cash_portfolio_name");
        var invest = new Account { Id = Guid.CreateVersion7(), Platform = Platform.Trading212, Name = "Invest" };
        var classic = new Account { Id = Guid.CreateVersion7(), Platform = Platform.Portu, Name = "Classic" };
        var cash = new Portfolio { Id = Guid.CreateVersion7(), AccountId = invest.Id, Name = "Mimo Pies" };
        var pie = new Portfolio { Id = Guid.CreateVersion7(), AccountId = invest.Id, Name = "Mimo Pies (7)", ExternalId = "7" };
        var lookalike = new Portfolio { Id = Guid.CreateVersion7(), AccountId = classic.Id, Name = "Mimo Pies" };

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261217191925_EnumTypes");

            context.AddRange(invest, classic, cash, pie, lookalike);
            await context.SaveChangesAsync();

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);
        var names = await check.Portfolios.ToDictionaryAsync(static portfolio => portfolio.Id, static portfolio => portfolio.Name);

        Assert.That(
            new[] { names[cash.Id], names[pie.Id], names[lookalike.Id] },
            Is.EqualTo(["Hotovost", "Mimo Pies (7)", "Mimo Pies"]),
            "a Pie's portfolio and another platform's keep their names");
    }
}
