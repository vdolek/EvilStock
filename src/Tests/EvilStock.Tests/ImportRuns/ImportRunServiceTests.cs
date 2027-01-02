using System.Text;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.ImportRuns;

public class ImportRunServiceTests
{
    private const string Deposit = "05.01.2026;Main;Vklad z bankovního účtu;;;;;;1 000,00;CZK;;";

    private const string Buy = "06.01.2026;Main;Nákup – ABC LN – 2 kusy;ABC LN;IE0000000001;2,0000;;8,0000;-16,00;GBP;;";

    private readonly List<ApplicationDbContext> contexts = [];

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("import_runs");
    }

    [SetUp]
    public async Task ClearRuns()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Entries.ExecuteDeleteAsync();
        await context.Transactions.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
        await context.Prices.ExecuteDeleteAsync();
    }

    [TearDown]
    public async Task DisposeContexts()
    {
        foreach (var context in this.contexts)
            await context.DisposeAsync();

        this.contexts.Clear();
    }

    [Test]
    public async Task APageHoldsItsRunsNewestFirst()
    {
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var account = new Account { Platform = Platform.Portu, Name = "Classic" };

            // One by one, so the database stores them in the order of their start.
            foreach (var hour in Enumerable.Range(0, 102))
            {
                context.ImportRuns.Add(new ImportRun
                {
                    Source = hour % 2 == 0 ? DataSource.Cnb : DataSource.Portu,
                    Account = hour % 2 == 0 ? null : account,
                    Started = start.AddHours(hour),
                    Finished = start.AddHours(hour),
                    Outcome = ImportOutcome.SucceededWithWarnings,
                    Warnings = "First\nSecond",
                });

                await context.SaveChangesAsync();
            }
        }

        var first = await this.Service().ListImportRuns(new ImportRunQuery([], HideUnchanged: false, Page: 1, PageSize: 50), CancellationToken.None);
        var last = await this.Service().ListImportRuns(new ImportRunQuery([], HideUnchanged: false, Page: 3, PageSize: 50), CancellationToken.None);
        var runs = first.Items;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(runs, Has.Count.EqualTo(50));
            Assert.That(first.Total, Is.EqualTo(102));
            Assert.That(runs[0].Started, Is.EqualTo(start.AddHours(101)));
            Assert.That(last.Items.Select(static run => run.Started), Is.EqualTo([start.AddHours(1), start]), "the last page holds the oldest runs");
            Assert.That(runs[0].AccountName, Is.EqualTo("Classic"));
            Assert.That(runs[0].Warnings, Is.EqualTo(["First", "Second"]), "a warning is a line");
            Assert.That(runs.Where(static run => run.Deletable).Select(static run => run.Started), Is.EqualTo([start.AddHours(101)]), "only the latest upload of an account is deletable");
        }
    }

    [Test]
    public async Task HidingUnchangedRunsLeavesOutOnlySuccessfulDownloadsThatAddedNothing()
    {
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var invest = new Account { Platform = Platform.Trading212, Name = "Invest" };
            var classic = new Account { Platform = Platform.Portu, Name = "Classic" };
            context.ImportRuns.AddRange(
                new ImportRun { Source = DataSource.Trading212, Account = invest, Started = start, Finished = start, Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Trading212, Account = invest, Started = start.AddHours(1), Finished = start.AddHours(1), Outcome = ImportOutcome.Succeeded, NewRows = 2 },
                new ImportRun { Source = DataSource.Trading212, Account = invest, Started = start.AddHours(2), Finished = start.AddHours(2), Outcome = ImportOutcome.Failed },
                new ImportRun { Source = DataSource.Trading212, Account = invest, Started = start.AddHours(3), Finished = start.AddHours(3), Outcome = ImportOutcome.SucceededWithWarnings, Warnings = "Late" },
                new ImportRun { Source = DataSource.Portu, Account = classic, Started = start.AddHours(4), Finished = start.AddHours(4), Outcome = ImportOutcome.Succeeded });
            await context.SaveChangesAsync();
        }

        var page = await this.Service().ListImportRuns(new ImportRunQuery([], HideUnchanged: true, Page: 1, PageSize: 20), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.Items.Select(static run => run.Started), Is.EqualTo([start.AddHours(4), start.AddHours(3), start.AddHours(2), start.AddHours(1)]), "an upload, a failure, a warning and new rows stay");
            Assert.That(page.Total, Is.EqualTo(4));
            Assert.That(page.Unchanged, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task TheListOfSourcesReachesPastTheRunsOfOtherSources()
    {
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var account = new Account { Platform = Platform.Portu, Name = "Classic" };
            context.ImportRuns.Add(new ImportRun { Source = DataSource.Portu, Account = account, Started = start, Finished = start, Outcome = ImportOutcome.Succeeded });
            var prices = Enumerable
                .Range(1, 100)
                .Select(hour => new ImportRun { Source = DataSource.Cnb, Started = start.AddHours(hour), Finished = start.AddHours(hour), Outcome = ImportOutcome.Succeeded });
            context.ImportRuns.AddRange(prices);
            await context.SaveChangesAsync();
        }

        var runs = (await this.Service().ListImportRuns(new ImportRunQuery([DataSource.Portu, DataSource.Revolut], HideUnchanged: false, Page: 1, PageSize: 100), CancellationToken.None)).Items;

        Assert.That(runs.Select(static run => run.Source), Is.EqualTo([DataSource.Portu]), "only the runs of the sources are listed");
    }

    [Test]
    public async Task DeletingTheLatestUploadRestoresTheStateBeforeIt()
    {
        var accountId = await this.CreateAccount("Classic");

        await this.Import(accountId, Deposit);

        var before = await this.Snapshot();
        var latest = await this.Import(
            accountId,
            Deposit,
            Buy,
            "07.01.2026;Other;Vklad z bankovního účtu;;;;;;500,00;CZK;;",
            "08.01.2026;Other;Nákup – XYZ GY – 1 kus;XYZ GY;IE0000000002;1,0000;;400,0000;-400,00;USD;;");

        await using (var pricing = TestDatabase.CreateContext(this.connectionString))
        {
            pricing.Prices.Add(new Price { AssetId = await pricing.Assets.Where(static asset => asset.Symbol == "ABC LN").Select(static asset => asset.Id).SingleAsync(), Day = new DateOnly(2026, 1, 6), Close = 8m });
            await pricing.SaveChangesAsync();
        }

        var outcome = await this.Service().DeleteImportRun(latest.ImportRunId, CancellationToken.None);
        var after = await this.Snapshot();
        var runs = (await this.Service().ListImportRuns(new ImportRunQuery([], HideUnchanged: false, Page: 1, PageSize: 100), CancellationToken.None)).Items;

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(ImportRunDeleteOutcome.Deleted));
            Assert.That(after, Is.EqualTo(before), "the portfolios the upload created go with its transactions");
            Assert.That(await context.Prices.CountAsync(), Is.EqualTo(1), "assets and their prices stay");
            Assert.That(runs[0].Deleted, Is.Not.Null, "the deleted run stays in the list");
            Assert.That(runs.Select(static run => run.Deletable), Is.EqualTo([false, true]), "the upload before it can be taken back next");
            Assert.That(
                await context.RawRecords.Select(record => record.ImportRunId == latest.ImportRunId).Distinct().ToListAsync(),
                Is.EqualTo([false]),
                "the rows of the deleted upload go, those of the upload before it stay");
        }
    }

    [Test]
    public async Task OnlyTheLatestSuccessfulUploadOfAnAccountIsDeletable()
    {
        var classicId = await this.CreateAccount("Classic");
        var pensionId = await this.CreateAccount("Pension");

        var older = await this.Import(classicId, Deposit);
        var latest = await this.Import(classicId, Buy);

        await this.Upload(classicId, "nonsense");
        await this.Import(pensionId, "05.01.2026;Main (DIP);Vklad z bankovního účtu;;;;;;1 000,00;CZK;;");

        var refused = await this.Service().DeleteImportRun(older.ImportRunId, CancellationToken.None);
        var missing = await this.Service().DeleteImportRun(Guid.NewGuid(), CancellationToken.None);
        var deleted = await this.Service().DeleteImportRun(latest.ImportRunId, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused, Is.EqualTo(ImportRunDeleteOutcome.NotDeletable));
            Assert.That(missing, Is.EqualTo(ImportRunDeleteOutcome.NotFound));
            Assert.That(deleted, Is.EqualTo(ImportRunDeleteOutcome.Deleted), "a refused file and an upload of another account come after it");
        }
    }

    [Test]
    public async Task TheLatestDownloadThatAddedTransactionsIsDeletableAndAPriceDownloadIsNot()
    {
        var accountId = await this.CreateAccount("Invest");
        var start = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        ImportRun Run(DataSource source, Guid? account, int hour, int newRows)
        {
            return new ImportRun
            {
                Source = source,
                AccountId = account,
                Started = start.AddHours(hour),
                Finished = start.AddHours(hour),
                Outcome = ImportOutcome.Succeeded,
                NewRows = newRows,
            };
        }

        var older = Run(DataSource.Trading212, accountId, 0, 2);
        var latest = Run(DataSource.Trading212, accountId, 1, 1);
        var unchanged = Run(DataSource.Trading212, accountId, 2, 0);
        var prices = Run(DataSource.Yahoo, account: null, 3, 5);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            // One by one, so the database numbers them in the order of their start.
            foreach (var run in new[] { older, latest, unchanged, prices })
            {
                context.ImportRuns.Add(run);
                await context.SaveChangesAsync();
            }
        }

        var runs = (await this.Service().ListImportRuns(new ImportRunQuery([], HideUnchanged: false, Page: 1, PageSize: 100), CancellationToken.None)).Items;

        Assert.That(
            runs.Where(static run => run.Deletable).Select(static run => run.Id),
            Is.EqualTo([latest.Id]),
            "a later download that added nothing does not hide the one before it");
    }

    [Test]
    public async Task ALaterDownloadThatRememberedAnItemNotStoredHidesTheOneBefore()
    {
        var accountId = await this.CreateAccount("Invest");
        var started = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        var older = new ImportRun { Source = DataSource.Trading212, AccountId = accountId, Started = started, Finished = started, Outcome = ImportOutcome.Succeeded, NewRows = 2 };
        var later = new ImportRun { Source = DataSource.Trading212, AccountId = accountId, Started = started.AddHours(1), Finished = started.AddHours(1), Outcome = ImportOutcome.SucceededWithWarnings };

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            context.ImportRuns.Add(older);
            await context.SaveChangesAsync();
            context.RawRecords.Add(new RawRecord { ImportRun = later, Line = 1, Content = "{}", SourceKey = "transaction:x1", UnstoredWarning = "Pohyb CASHBACK se neukládá" });
            await context.SaveChangesAsync();
        }

        var outcome = await this.Service().DeleteImportRun(older.Id, CancellationToken.None);

        Assert.That(outcome, Is.EqualTo(ImportRunDeleteOutcome.NotDeletable), "the next download would take the remembered item for a stored page and stop");
    }

    [Test]
    public async Task APreviewCountsWhatTheDeleteTakesBack()
    {
        var classicId = await this.CreateAccount("Classic");
        var pensionId = await this.CreateAccount("Pension");

        await this.Import(classicId, Deposit);

        var latest = await this.Import(
            classicId,
            Buy,
            "07.01.2026;Other;Vklad z bankovního účtu;;;;;;500,00;CZK;;",
            "08.01.2026;Main;Převod do Main (DIP);;;;;;-40,00;CZK;;");

        await this.Import(pensionId, "08.01.2026;Main (DIP);Převod z Main;;;;;;40,00;CZK;;");

        var preview = await this.Service().PreviewImportRunDelete(latest.ImportRunId, CancellationToken.None);
        var before = await this.Snapshot();
        await this.Service().DeleteImportRun(latest.ImportRunId, CancellationToken.None);
        var after = await this.Snapshot();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(preview.Value, Is.EqualTo(new ImportRunDeletionItem { Transactions = 3, EmptyPortfolios = 1, UnpairedTransfers = 1, Purchases = 0 }));
            Assert.That(before.Transactions - after.Transactions, Is.EqualTo(3), "the preview counts the transactions the delete removes");
            Assert.That(
                (await this.Service().PreviewImportRunDelete(latest.ImportRunId, CancellationToken.None)).Value,
                Is.EqualTo(ImportRunDeleteOutcome.NotDeletable),
                "a deleted run has nothing to preview");
        }
    }

    [Test]
    public async Task DeletingAnUploadUnpairsTheTransfersOfAnotherAccount()
    {
        var classicId = await this.CreateAccount("Classic");
        var pensionId = await this.CreateAccount("Pension");

        var transferOut = await this.Import(classicId, Deposit, "06.01.2026;Main;Převod do Main (DIP);;;;;;-40,00;CZK;;");

        await this.Import(pensionId, "06.01.2026;Main (DIP);Převod z Main;;;;;;40,00;CZK;;");

        var outcome = await this.Service().DeleteImportRun(transferOut.ImportRunId, CancellationToken.None);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var transferIn = await context.Transactions.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(ImportRunDeleteOutcome.Deleted));
            Assert.That(transferIn.TransferOutTransactionId, Is.Null, "the other side waits for its pair again");
        }
    }

    private static MemoryStream Stream(params string[] rows)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes("﻿" + PortuCsv.Header + "\r\n" + string.Join("\r\n", rows) + "\r\n"));
    }

    private ImportRunService Service()
    {
        var context = this.CreateContext();

        return ImportRunServices.Create(context);
    }

    private async Task<PortuImportItem> Import(Guid accountId, params string[] rows)
    {
        var result = await this.Upload(accountId, rows);

        return (PortuImportItem)result.Value;
    }

    private async Task<PortuImportResult> Upload(Guid accountId, params string[] rows)
    {
        var context = this.CreateContext();
        var service = new PortuImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new PortuTransferPairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<PortuImportService>.Instance);

        return await service.ImportPortu(accountId, Stream(rows), acceptMissing: false, CancellationToken.None);
    }

    private ApplicationDbContext CreateContext()
    {
        var context = TestDatabase.CreateContext(this.connectionString);

        this.contexts.Add(context);

        return context;
    }

    private async Task<Guid> CreateAccount(string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = Platform.Portu, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }

    private async Task<DataState> Snapshot()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var portfolios = await context.Portfolios.Select(static portfolio => portfolio.Name).Order().ToListAsync();
        var transactions = await context.Transactions.CountAsync();
        var entries = await context.Entries.CountAsync();

        return new DataState(string.Join(',', portfolios), transactions, entries);
    }

    private sealed record DataState(string Portfolios, int Transactions, int Entries);
}
