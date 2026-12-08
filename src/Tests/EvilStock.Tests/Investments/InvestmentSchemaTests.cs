using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Investments;

public class InvestmentSchemaTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("investment_schema");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Accounts.ExecuteDeleteAsync();
    }

    [Test]
    public async Task TheMigrationAddsTheThreeCurrencies()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        var currencies = await context.Assets
            .OrderBy(static asset => asset.Symbol)
            .Select(static asset => new { asset.Symbol, asset.QuoteAssetId, asset.PriceSource })
            .ToListAsync();

        Assert.That(
            currencies.Select(static asset => (asset.Symbol, asset.QuoteAssetId, asset.PriceSource)),
            Is.EqualTo([("CZK", (Guid?)null, PriceSource.None), ("EUR", Asset.CzkId, PriceSource.Cnb), ("USD", Asset.CzkId, PriceSource.Cnb)]));
    }

    [Test]
    public async Task AQuantityKeepsEighteenDecimalPlaces()
    {
        const decimal quantity = 1234567890.123456789012345678m;

        var transactionId = await this.AddTransaction(dedupeKey: null, transferOutTransactionId: null, quantity);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stored = await context.Entries
            .Where(entry => entry.TransactionId == transactionId)
            .Select(static entry => entry.Quantity)
            .SingleAsync();

        Assert.That(stored, Is.EqualTo(quantity));
    }

    [Test]
    public async Task AnAccountNameIsUniqueWithinItsPlatform()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        context.Accounts.Add(new Account { Platform = Platform.Portu, Name = "Main" });
        context.Accounts.Add(new Account { Platform = Platform.Revolut, Name = "Main" });
        await context.SaveChangesAsync();

        context.Accounts.Add(new Account { Platform = Platform.Portu, Name = "Main" });

        Assert.That(async () => await context.SaveChangesAsync(), Throws.InstanceOf<DbUpdateException>());
    }

    [Test]
    public async Task ADedupeKeyIsUniqueWithinItsPortfolio()
    {
        await this.AddTransaction("key", transferOutTransactionId: null, 1);
        await this.AddTransaction(dedupeKey: null, transferOutTransactionId: null, 1);
        await this.AddTransaction(dedupeKey: null, transferOutTransactionId: null, 1);

        Assert.That(async () => await this.AddTransaction("key", transferOutTransactionId: null, 1), Throws.InstanceOf<DbUpdateException>());
    }

    [Test]
    public async Task ATransferOutPairsWithOneTransferIn()
    {
        var transferOutId = await this.AddTransaction(dedupeKey: null, transferOutTransactionId: null, -1);
        await this.AddTransaction(dedupeKey: null, transferOutId, 1);

        Assert.That(async () => await this.AddTransaction(dedupeKey: null, transferOutId, 1), Throws.InstanceOf<DbUpdateException>());
    }

    /// <summary>
    /// A transaction of one CZK entry in the one portfolio of the test account.
    /// </summary>
    private async Task<Guid> AddTransaction(string? dedupeKey, Guid? transferOutTransactionId, decimal quantity)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        var portfolioId = await PortfolioId(context);
        var transaction = new Transaction
        {
            PortfolioId = portfolioId,
            Day = new DateOnly(2026, 1, 5),
            Kind = TransactionKind.Deposit,
            DedupeKey = dedupeKey,
            TransferOutTransactionId = transferOutTransactionId,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = quantity }],
        };

        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();

        return transaction.Id;
    }

    private static async Task<Guid> PortfolioId(ApplicationDbContext context)
    {
        var portfolioId = await context.Portfolios
            .Select(static portfolio => (Guid?)portfolio.Id)
            .SingleOrDefaultAsync();

        if (portfolioId is { } existing)
            return existing;

        var portfolio = new Portfolio { Name = "Main", Account = new Account { Platform = Platform.Portu, Name = "Main" } };

        context.Portfolios.Add(portfolio);
        await context.SaveChangesAsync();

        return portfolio.Id;
    }
}
