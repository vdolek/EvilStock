using EvilBrains.EvilStock.Api.Contract.Shares;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Shares;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Shares;

public class ShareEntryServiceTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);

    private readonly FixedClock clock = new(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("share_entry");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Entries.ExecuteDeleteAsync();
        await context.Transactions.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Prices.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task EntriesListNewestFirstWithTheSharesHeldAndASaleWithdrawsItsProceedsLessTheFeeInTheStocksCurrency()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares, Asset.EurId);

        await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-02-15", 10), CancellationToken.None));
        await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-15", 3), CancellationToken.None));
        var sale = await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 5, 12.5m, 1.25m), CancellationToken.None));

        var listed = (ShareEntriesItem)(await this.Run(async service => await service.ListShareEntries(accountId, CancellationToken.None))).Value!;
        var euros = await this.Cash(Asset.EurId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(listed.Held, Is.EqualTo(8));
            Assert.That(
                listed.Entries.Select(static entry => (entry.Day, entry.Kind, entry.Quantity, entry.PricePerShare, entry.Fee)),
                Is.EqualTo(
                [
                    (new DateOnly(2026, 5, 20), ShareEntryKind.Sale, 5, (decimal?)12.5m, (decimal?)1.25m),
                    (new DateOnly(2026, 5, 15), ShareEntryKind.Vesting, 3, null, null),
                    (new DateOnly(2026, 2, 15), ShareEntryKind.Vesting, 10, null, null),
                ]));
            Assert.That(listed.Entries[0], Is.EqualTo(sale.Value));
            Assert.That(euros, Is.EqualTo([(TransactionKind.Sell, 62.5m), (TransactionKind.Fee, -1.25m), (TransactionKind.Withdrawal, -61.25m)]).AsCollection, "the portfolio keeps no cash after a sale");
            Assert.That(await this.PortfolioNames(), Is.EqualTo(["SHARE"]), "the portfolio carries the stock's symbol");
        }
    }

    [Test]
    public async Task AnEntryLeavingFewerThanNoSharesAtTheEndOfADayIsRefusedAndSavesNothing()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);
        var vesting = (ShareEntryItem)(await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-15", 10), CancellationToken.None))).Value!;

        var tooMany = await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 11, 10, 0), CancellationToken.None));
        var tooEarly = await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-14", 10, 10, 0), CancellationToken.None));
        var sale = (ShareEntryItem)(await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-15", 10, 10, 1), CancellationToken.None))).Value!;
        var vestingSoldFrom = await this.Delete(accountId, vesting.Id);
        var saleDeleted = await this.Delete(accountId, sale.Id);
        var afterSale = await this.CountTransactions();
        var vestingDeleted = await this.Delete(accountId, vesting.Id);

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tooMany.Value, Is.EqualTo(new ShareEntryRejection("K 20. 5. 2026 je v držení 10 ks, prodat 11 ks nejde.")));
            Assert.That(tooEarly.Value, Is.EqualTo(new ShareEntryRejection("K 14. 5. 2026 je v držení 0 ks, prodat 10 ks nejde.")), "a sale before the vesting leaves fewer than no shares");
            Assert.That(vestingSoldFrom?.Value, Is.EqualTo(new ShareEntryRejection("Bez přidělení z 15. 5. 2026 by prodej z 15. 5. 2026 neměl dost kusů.")), "a vesting already sold from cannot be deleted");
            Assert.That(saleDeleted, Is.Null);
            Assert.That(afterSale, Is.EqualTo(1), "the sale is deleted with its fee and withdrawal");
            Assert.That(vestingDeleted, Is.Null);
            Assert.That(await context.Portfolios.CountAsync(), Is.Zero, "the portfolio is deleted with its last entry");
        }
    }

    [Test]
    public async Task AnInvalidEntryIsRefused()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);
        var otherId = await this.CreateAccount(Platform.Trezor);
        var vesting = (ShareEntryItem)(await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-15", 10), CancellationToken.None))).Value!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Run(static async service => await service.AddVesting(Guid.NewGuid(), Vesting("2026-05-15", 1), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.AccountNotFound));
            Assert.That((await this.Run(async service => await service.AddVesting(otherId, Vesting("2026-05-15", 1), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.NotEmployeeSharesAccount));
            Assert.That((await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-06-02", 1), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.DayOutOfRange), "a day after today is refused");
            Assert.That((await this.Run(async service => await service.AddVesting(accountId, Vesting("1999-12-31", 1), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.DayOutOfRange));
            Assert.That((await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 2, 0.0000001m, 0), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.PriceTooPrecise));
            Assert.That((await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 2, 10, 0.0000001m), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.FeeTooPrecise));
            Assert.That((await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 2, 10, 20), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.FeeNotBelowProceeds));
            Assert.That((await this.Delete(accountId, Guid.NewGuid()))?.Value, Is.EqualTo(ShareEntryFailure.EntryNotFound));
            Assert.That((await this.Delete(otherId, vesting.Id))?.Value, Is.EqualTo(ShareEntryFailure.NotEmployeeSharesAccount), "an entry is deleted only through its own account");
            Assert.That((await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-16", ShareLimits.MaxQuantity), CancellationToken.None))).Value, Is.EqualTo(ShareEntryFailure.HoldingAboveLimit));
            Assert.That(await this.CountTransactions(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task TheSharesHeldAreValuedAtTheLastCloseAndTheRateOfItsDay()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares, Asset.EurId);
        await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-15", 10), CancellationToken.None));

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var shareId = await context.Accounts
                .Where(account => account.Id == accountId)
                .Select(static account => account.ShareAssetId!.Value)
                .SingleAsync();

            context.Prices.AddRange(
                new Price { AssetId = shareId, Day = new DateOnly(2026, 5, 28), Close = 11 },
                new Price { AssetId = shareId, Day = new DateOnly(2026, 5, 29), Close = 12 },
                new Price { AssetId = Asset.EurId, Day = new DateOnly(2026, 5, 28), Close = 24.5m },
                new Price { AssetId = Asset.EurId, Day = new DateOnly(2026, 6, 1), Close = 26 });
            await context.SaveChangesAsync();
        }

        var listed = (ShareEntriesItem)(await this.Run(async service => await service.ListShareEntries(accountId, CancellationToken.None))).Value!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That((listed.Price, listed.PriceDay), Is.EqualTo(((decimal?)12m, (DateOnly?)new DateOnly(2026, 5, 29))));
            Assert.That(listed.Rate, Is.EqualTo(24.5m), "the rate is the last one on or before the price's day");
            Assert.That(listed.Value, Is.EqualTo(2940m));
        }
    }

    [Test]
    public async Task AStoredSplitGrowsTheSharesHeldBeforeItAndGoesWithThem()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            context.Splits.Add(new Split { AssetId = (await context.Accounts.SingleAsync()).ShareAssetId!.Value, Day = new DateOnly(2026, 3, 1), Ratio = 2 });
            await context.SaveChangesAsync();
        }

        var vesting = (ShareEntryItem)(await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-02-15", 10), CancellationToken.None))).Value!;
        var sale = await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 15, 12, 0), CancellationToken.None));
        var listed = (ShareEntriesItem)(await this.Run(async service => await service.ListShareEntries(accountId, CancellationToken.None))).Value!;

        await this.Delete(accountId, ((ShareEntryItem)sale.Value!).Id);
        await this.Delete(accountId, vesting.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sale.Value, Is.InstanceOf<ShareEntryItem>(), "the split shares can be sold");
            Assert.That(listed.Held, Is.EqualTo(5));
            Assert.That(listed.Entries, Has.Count.EqualTo(2), "a split is no entry of the user");
            Assert.That(await this.CountTransactions(), Is.Zero);
        }
    }

    [Test]
    public async Task ASplitThatLeftASaleShortLetsEveryEntryButAWorseningOneThrough()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);
        var vesting = (ShareEntryItem)(await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-01-15", 10), CancellationToken.None))).Value!;
        var sale = (ShareEntryItem)(await this.Run(async service => await service.AddSale(accountId, Sale("2026-03-15", 8, 12, 0), CancellationToken.None))).Value!;
        await this.AddSplit(new DateOnly(2026, 2, 1), 0.25m);

        var added = await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-01-20", 1), CancellationToken.None));
        var worse = await this.Delete(accountId, vesting.Id);
        var unrelated = await this.Delete(accountId, ((ShareEntryItem)added.Value!).Id);
        var sold = await this.Delete(accountId, sale.Id);
        var listed = (ShareEntriesItem)(await this.Run(async service => await service.ListShareEntries(accountId, CancellationToken.None))).Value!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(worse, Is.Not.Null, "the delete of the vesting worsens the shortfall");
            Assert.That(unrelated, Is.Not.Null, "so does the delete of the smaller one");
            Assert.That(sold, Is.Null);
            Assert.That(listed.Held, Is.EqualTo(2.75m), "the split is booked once no sale is short");
        }
    }

    [Test]
    public async Task AFractionASplitLeftCanBeSold()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);
        await this.AddSplit(new DateOnly(2026, 3, 1), 0.25m);
        await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-02-15", 10), CancellationToken.None));

        await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 2.5m, 12, 0), CancellationToken.None));

        var listed = (ShareEntriesItem)(await this.Run(async service => await service.ListShareEntries(accountId, CancellationToken.None))).Value!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(listed.Held, Is.Zero);
            Assert.That(listed.Entries[0].Quantity, Is.EqualTo(2.5m));
        }
    }

    [Test]
    public async Task AHoldingASplitPushedOverTheLimitCanBeSoldAndNotRaised()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);
        await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-02-15", 900_000), CancellationToken.None));
        await this.AddSplit(new DateOnly(2026, 3, 1), 2);

        var raised = await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-15", 1), CancellationToken.None));
        var sold = await this.Run(async service => await service.AddSale(accountId, Sale("2026-05-20", 10, 12, 0), CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(raised.Value, Is.EqualTo(ShareEntryFailure.HoldingAboveLimit));
            Assert.That(sold.Value, Is.InstanceOf<ShareEntryItem>());
        }
    }

    [Test]
    public async Task AnAccountEnteredByHandHasDataAsOfToday()
    {
        var accountId = await this.CreateAccount(Platform.EmployeeShares);
        await this.Run(async service => await service.AddVesting(accountId, Vesting("2026-05-15", 10), CancellationToken.None));

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var result = await new InvestmentHistoryService(context, this.clock).GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, to: null, CancellationToken.None);
        var history = (Api.Contract.Investments.InvestmentHistoryItem)result.Value;

        Assert.That(history.Portfolios.Single().DataAsOf, Is.EqualTo(Today));
    }

    private static ShareVestingCreate Vesting(string day, int quantity)
    {
        return new ShareVestingCreate { Day = DateOnly.Parse(day, CultureInfo.InvariantCulture), Quantity = quantity };
    }

    private static ShareSaleCreate Sale(string day, decimal quantity, decimal pricePerShare, decimal fee)
    {
        return new ShareSaleCreate { Day = DateOnly.Parse(day, CultureInfo.InvariantCulture), Quantity = quantity, PricePerShare = pricePerShare, Fee = fee };
    }

    private async Task<T> Run<T>(Func<ShareEntryService, Task<T>> action)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new ShareEntryService(context, new PostgresDistributedLock(context, TestUserContext.Default()), new PriceDownloadSignal(), this.clock);

        return await action(service);
    }

    private async Task<ShareEntryRefusal?> Delete(Guid accountId, Guid entryId)
    {
        return await this.Run(async service => await service.DeleteShareEntry(accountId, entryId, CancellationToken.None));
    }

    private async Task AddSplit(DateOnly day, decimal ratio)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        context.Splits.Add(new Split { AssetId = (await context.Accounts.SingleAsync()).ShareAssetId!.Value, Day = day, Ratio = ratio });
        await context.SaveChangesAsync();
    }

    private async Task<int> CountTransactions()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.Transactions.CountAsync();
    }

    private async Task<List<(TransactionKind Kind, decimal Quantity)>> Cash(Guid currencyId)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        var entries = await context.Entries
            .Where(entry => entry.AssetId == currencyId)
            .Select(static entry => new { entry.Transaction!.Kind, entry.Quantity })
            .ToListAsync();

        return entries.Select(static entry => (entry.Kind, entry.Quantity)).OrderBy(static entry => entry.Kind == TransactionKind.Withdrawal).ThenByDescending(static entry => entry.Quantity).ToList();
    }

    private async Task<List<string>> PortfolioNames()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.Portfolios
            .Select(static portfolio => portfolio.Name)
            .ToListAsync();
    }

    private async Task<Guid> CreateAccount(Platform platform, Guid? quoteAssetId = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var share = platform == Platform.EmployeeShares
            ? new Asset { Id = Guid.CreateVersion7(), Kind = AssetKind.Stock, Symbol = "SHARE", QuoteAssetId = quoteAssetId ?? Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = "SHARE" }
            : null;
        var account = new Account { Platform = platform, Name = platform.ToString(), ShareAsset = share };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
