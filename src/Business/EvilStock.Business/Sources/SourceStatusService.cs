using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Api.Contract.Sources;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Sources;

internal sealed class SourceStatusService(
    ApplicationDbContext dbContext,
    ITrading212DownloadService trading212,
    IWalletDownloadService wallets,
    IPriceDownloadService prices,
    TimeProvider clock) : ISourceStatusService
{
    private static readonly IReadOnlyList<SourceDefinition> Definitions =
    [
        new(ImportPage.Portu, [Platform.Portu], [DataSource.Portu]),
        new(ImportPage.Trading212, [Platform.Trading212], [DataSource.Trading212]),
        new(ImportPage.Revolut, [Platform.Revolut], [DataSource.Revolut]),
        new(ImportPage.Trezor, [Platform.Trezor], [DataSource.Trezor, DataSource.AnyCoin, DataSource.Blockchain]),
        new(ImportPage.EmployeeShares, [Platform.EmployeeShares], []),
        new(ImportPage.Prices, [], [DataSource.Cnb, DataSource.Csu, DataSource.Yahoo]),
    ];

    private static readonly IReadOnlyList<DataSource> Downloads =
        [DataSource.Trading212, DataSource.Blockchain, DataSource.Cnb, DataSource.Csu, DataSource.Yahoo];

    public async Task<IReadOnlyList<SourceStatusItem>> ListSourceStatuses(CancellationToken token)
    {
        var accounts = await dbContext.Accounts
            .OrderBy(static account => account.Name)
            .ThenBy(static account => account.Platform)
            .ThenBy(static account => account.Id)
            .Select(static account => new SourceAccount(account.Id, account.Platform, account.Name))
            .ToListAsync(token);

        var uploaded = await AccountDataDays.ListByAccount(dbContext, token);

        var runs = await this.ListLastRuns(token);

        var trading212State = await trading212.GetTrading212DownloadState(token);
        var walletState = await wallets.GetWalletDownloadState(token);
        var priceState = await prices.GetPriceDownloadState(token);
        var today = PragueCalendar.Today(clock);

        var items = new List<SourceStatusItem>(Definitions.Count);

        foreach (var definition in Definitions)
        {
            var own = accounts.Where(account => definition.Platforms.Contains(account.Platform)).ToList();
            var ownRuns = runs
                .Where(run => definition.Sources.Contains(run.Source))
                .OrderByDescending(static run => run.Started)
                .ThenByDescending(static run => run.Id)
                .ToList();
            var days = own.ConvertAll(account => DataAsOf(account, uploaded, today));

            items.Add(new SourceStatusItem
            {
                Page = definition.Page,
                Accounts = own.ConvertAll(static account => account.Name),
                LastRun = ownRuns.FirstOrDefault(),
                Failed = ownRuns.Exists(static run => run.Outcome == ImportOutcome.Failed),
                LastDownload = ownRuns.Find(static run => Downloads.Contains(run.Source))?.Started,
                DataAsOf = days.Count == 0 || days.Contains(null) ? null : days.Min(),
                NextDownload = definition.Page switch
                {
                    ImportPage.Trading212 => trading212State.NextDownload,
                    ImportPage.Trezor => walletState.NextDownload,
                    ImportPage.Prices => priceState.NextDownload,
                    ImportPage.Portu or ImportPage.Revolut or ImportPage.EmployeeShares => null,
                    _ => throw new UnreachableException(),
                },
                CanDownload = definition.Page switch
                {
                    ImportPage.Trading212 => trading212State.Configured,
                    ImportPage.Trezor => walletState.Addresses > 0,
                    ImportPage.Prices => true,
                    ImportPage.Portu or ImportPage.Revolut or ImportPage.EmployeeShares => false,
                    _ => throw new UnreachableException(),
                },
            });
        }

        return items;
    }

    /// <summary>
    /// The newest run of each kind of import and account that was not deleted. A run without an account, such as a
    /// download that failed before its account existed, counts only while no newer run of its kind exists.
    /// </summary>
    private async Task<List<ImportRunItem>> ListLastRuns(CancellationToken token)
    {
        var lastRuns = await dbContext.ImportRuns
            .Where(static run => run.Deleted == null)
            .GroupBy(static run => new { run.Source, run.AccountId })
            .Select(static group => group.OrderByDescending(static run => run.Started).ThenByDescending(static run => run.Id).First().Id)
            .ToListAsync(token);

        var items = await dbContext.ImportRuns
            .Where(run => lastRuns.Contains(run.Id))
            .Select(ImportRunItems.FromRun)
            .ToListAsync(token);

        return items.Where(run => run.AccountId is not null || !items.Exists(other => other.Source == run.Source && other.Started > run.Started)).ToList();
    }

    /// <summary>
    /// An account entered by hand is current; another one is as of its last upload or download.
    /// </summary>
    private static DateOnly? DataAsOf(SourceAccount account, Dictionary<Guid, DateOnly> uploaded, DateOnly today)
    {
        if (account.Platform == Platform.EmployeeShares)
            return today;

        return uploaded.TryGetValue(account.Id, out var day) ? day : null;
    }

    private sealed record SourceDefinition(ImportPage Page, IReadOnlyList<Platform> Platforms, IReadOnlyList<DataSource> Sources);

    private sealed record SourceAccount(Guid Id, Platform Platform, string Name);
}
