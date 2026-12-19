using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Assets;

public class CurrencyAssetsTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("currency_assets");
    }

    [Test]
    public async Task TwoTransactionsCreatingOneCurrencyAtOnceBothCommitOneAsset()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);
        await using var firstTransaction = await first.Database.BeginTransactionAsync();
        await using var secondTransaction = await second.Database.BeginTransactionAsync();

        var firstResolved = await CurrencyAssets.Resolve(first, ["GBP", "CHF"], CancellationToken.None);
        var secondResolving = CurrencyAssets.Resolve(second, ["CHF", "GBP", "EUR"], CancellationToken.None);
        await Task.Delay(TimeSpan.FromMilliseconds(500));
        var waited = !secondResolving.IsCompleted;

        await firstTransaction.CommitAsync();
        var secondResolved = await secondResolving;
        await secondTransaction.CommitAsync();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stored = await context.Assets
            .Where(static asset => asset.Kind == AssetKind.Currency && (asset.Symbol == "GBP" || asset.Symbol == "CHF"))
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waited, Is.True, "the second insert waits for the first transaction");
            Assert.That(stored, Has.Count.EqualTo(2), "a currency is one asset");
            Assert.That(firstResolved.Created.Select(static asset => asset.Symbol), Is.EquivalentTo(["GBP", "CHF"]));
            Assert.That(secondResolved.Created, Is.Empty, "the second transaction creates nothing the first created");
            Assert.That(secondResolved.Assets["GBP"].Id, Is.EqualTo(firstResolved.Assets["GBP"].Id));
            Assert.That(secondResolved.Assets["EUR"].PriceSource, Is.EqualTo(PriceSource.Cnb), "an existing currency is resolved");
        }
    }
}
