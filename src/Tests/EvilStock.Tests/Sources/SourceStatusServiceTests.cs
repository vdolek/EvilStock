using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Api.Contract.Sources;
using EvilBrains.EvilStock.Api.Contract.Trading212;
using EvilBrains.EvilStock.Api.Contract.Wallets;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Sources;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;

namespace EvilBrains.EvilStock.Tests.Sources;

public class SourceStatusServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("source_statuses");
    }

    [Test]
    public async Task ASourceIsAsOldAsItsOldestAccountAndShowsItsNewestRun()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var classic = new Account { Platform = Platform.Portu, Name = "Classic" };
            var pension = new Account { Platform = Platform.Portu, Name = "Pension" };
            var shares = new Account { Platform = Platform.EmployeeShares, Name = "Shares" };
            context.Accounts.AddRange(classic, pension, shares);
            context.ImportRuns.AddRange(
                new ImportRun { Source = DataSource.Portu, Account = classic, Started = Now.AddDays(-10), Finished = Now.AddDays(-10), Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Portu, Account = pension, Started = Now.AddDays(-2), Finished = Now.AddDays(-2), Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Portu, Account = classic, Started = Now.AddHours(-1), Finished = Now.AddHours(-1), Outcome = ImportOutcome.Failed, Error = "Bad file" },
                new ImportRun { Source = DataSource.Cnb, Started = Now.AddHours(-3), Finished = Now.AddHours(-3), Outcome = ImportOutcome.Succeeded });
            await context.SaveChangesAsync();
        }

        var statuses = await this.Service().ListSourceStatuses(CancellationToken.None);
        var portu = statuses.Single(static status => status.Page == ImportPage.Portu);
        var employeeShares = statuses.Single(static status => status.Page == ImportPage.EmployeeShares);
        var prices = statuses.Single(static status => status.Page == ImportPage.Prices);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(statuses.Select(static status => status.Page), Is.EqualTo(Enum.GetValues<ImportPage>()), "every Import page in order");
            Assert.That(portu.Accounts, Is.EqualTo(["Classic", "Pension"]));
            Assert.That(portu.DataAsOf, Is.EqualTo(new DateOnly(2026, 12, 5)), "the oldest account's last run that did not fail");
            Assert.That(portu.LastRun?.Outcome, Is.EqualTo(ImportOutcome.Failed), "the newest run, failed or not");
            Assert.That(portu.Failed, Is.True);
            Assert.That(employeeShares.DataAsOf, Is.EqualTo(new DateOnly(2026, 12, 15)), "an account entered by hand is current");
            Assert.That(prices.DataAsOf, Is.Null);
            Assert.That(prices.LastRun?.Source, Is.EqualTo(DataSource.Cnb));
        }
    }

    [Test]
    public async Task AFailureOfOneKindOrAccountShowsBehindANewerRunAndAnAccountWithoutDataLeavesNoDay()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var first = new Account { Platform = Platform.Trezor, Name = "First" };
            var second = new Account { Platform = Platform.Trezor, Name = "Second" };
            var revolut = new Account { Platform = Platform.Revolut, Name = "Crypto" };
            context.Accounts.AddRange(first, second, revolut);
            context.ImportRuns.AddRange(
                new ImportRun { Source = DataSource.Blockchain, Account = first, Started = Now.AddHours(-2), Finished = Now.AddHours(-2), Outcome = ImportOutcome.Failed, Error = "Timeout" },
                new ImportRun { Source = DataSource.Blockchain, Account = second, Started = Now.AddHours(-1), Finished = Now.AddHours(-1), Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.AnyCoin, Account = second, Started = Now.AddMinutes(-10), Finished = Now.AddMinutes(-10), Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Revolut, Account = revolut, Started = Now.AddDays(-1), Finished = Now.AddDays(-1), Outcome = ImportOutcome.Failed, Error = "Bad file" },
                new ImportRun { Source = DataSource.Revolut, Account = revolut, Started = Now.AddHours(-1), Finished = Now.AddHours(-1), Outcome = ImportOutcome.Succeeded, Deleted = Now });
            await context.SaveChangesAsync();
        }

        var statuses = await this.Service().ListSourceStatuses(CancellationToken.None);
        var trezor = statuses.Single(static status => status.Page == ImportPage.Trezor);
        var revolutStatus = statuses.Single(static status => status.Page == ImportPage.Revolut);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(trezor.Failed, Is.True, "the first account's newest download failed");
            Assert.That(trezor.LastRun?.Source, Is.EqualTo(DataSource.AnyCoin));
            Assert.That(trezor.LastDownload, Is.EqualTo(Now.AddHours(-1)), "an upload is no download");
            Assert.That(trezor.DataAsOf, Is.Null, "the first account has no data");
            Assert.That(revolutStatus.LastRun?.Outcome, Is.EqualTo(ImportOutcome.Failed), "a deleted run is left out");
        }
    }

    [Test]
    public async Task ADownloadThatFailedBeforeItsAccountExistedClearsWithANewerRun()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var invest = new Account { Platform = Platform.Trading212, Name = "Invest" };
            context.Accounts.Add(invest);
            context.ImportRuns.AddRange(
                new ImportRun { Source = DataSource.Trading212, Started = Now.AddDays(-1), Finished = Now.AddDays(-1), Outcome = ImportOutcome.Failed, Error = "Timeout" },
                new ImportRun { Source = DataSource.Trading212, Account = invest, Started = Now.AddHours(-1), Finished = Now.AddHours(-1), Outcome = ImportOutcome.Succeeded });
            await context.SaveChangesAsync();
        }

        var statuses = await this.Service().ListSourceStatuses(CancellationToken.None);
        var trading212 = statuses.Single(static status => status.Page == ImportPage.Trading212);

        Assert.That(trading212.Failed, Is.False, "a newer download of the source supersedes a failure without an account");
    }

    [Test]
    public async Task OfRunsStartedAtOnceTheLastIsTheOneWithTheGreatestId()
    {
        ImportRun[] runs;
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var first = new Account { Platform = Platform.Trading212, Name = "First" };
            var second = new Account { Platform = Platform.Trading212, Name = "Second" };
            runs =
            [
                new ImportRun { Source = DataSource.Trading212, Account = first, Started = Now, Finished = Now, Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Trading212, Account = second, Started = Now, Finished = Now, Outcome = ImportOutcome.Succeeded },
            ];
            context.Accounts.AddRange(first, second);
            context.ImportRuns.AddRange(runs);
            await context.SaveChangesAsync();
        }

        var statuses = await this.Service().ListSourceStatuses(CancellationToken.None);
        var trading212 = statuses.Single(static status => status.Page == ImportPage.Trading212);

        Assert.That(trading212.LastRun?.Id, Is.EqualTo(runs.Max(static run => run.Id)), "a tie on the start breaks on the id");
    }

    private SourceStatusService Service()
    {
        return new SourceStatusService(
            TestDatabase.CreateContext(this.connectionString),
            new Trading212State(),
            new WalletState(),
            new PriceState(),
            new FixedClock(new DateTimeOffset(Now)));
    }

    private sealed class Trading212State : ITrading212DownloadService
    {
        public Task DownloadTrading212(Trading212DownloadTrigger trigger, CancellationToken token) => throw new NotSupportedException();

        public Task<Trading212DownloadRequestOutcome> RequestTrading212Download(CancellationToken token) => throw new NotSupportedException();

        public Task<Trading212DownloadStateItem> GetTrading212DownloadState(CancellationToken token) =>
            Task.FromResult(new Trading212DownloadStateItem { Configured = false, Running = false });
    }

    private sealed class WalletState : IWalletDownloadService
    {
        public Task DownloadWallets(WalletDownloadTrigger trigger, CancellationToken token) => throw new NotSupportedException();

        public Task<WalletDownloadRequestOutcome> RequestWalletDownload(CancellationToken token) => throw new NotSupportedException();

        public Task<WalletDownloadStateItem> GetWalletDownloadState(CancellationToken token) =>
            Task.FromResult(new WalletDownloadStateItem { Addresses = 0, Networks = 0, Running = false });
    }

    private sealed class PriceState : IPriceDownloadService
    {
        public Task<PriceDownloadItem> DownloadPrices(PriceDownloadTrigger trigger, CancellationToken token) => throw new NotSupportedException();

        public Task<PriceDownloadStateItem> GetPriceDownloadState(CancellationToken token) =>
            Task.FromResult(new PriceDownloadStateItem { Sources = [], Pending = false, NextDownload = Now.AddMinutes(30) });
    }
}
