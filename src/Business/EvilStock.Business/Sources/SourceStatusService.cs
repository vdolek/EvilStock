using System.Diagnostics;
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
        new(ImportPage.EmployeeShares, [Platform.Ibi], []),
        new(ImportPage.Prices, [], [DataSource.Cnb, DataSource.Yahoo]),
    ];

    public async Task<IReadOnlyList<SourceStatusItem>> ListSourceStatuses(CancellationToken token)
    {
        var accounts = await dbContext.Accounts
            .OrderBy(static account => account.Name)
            .Select(static account => new SourceAccount(account.Id, account.Platform, account.Name))
            .ToListAsync(token);

        var uploaded = await AccountDataDays.ListByAccount(dbContext, token);

        var lastRuns = await dbContext.ImportRuns
            .GroupBy(static run => run.Source)
            .Select(static group => group.OrderByDescending(static run => run.Started).ThenByDescending(static run => run.Id).First().Id)
            .ToListAsync(token);

        var runs = await dbContext.ImportRuns
            .Where(run => lastRuns.Contains(run.Id))
            .Select(ImportRunItems.FromRun)
            .ToListAsync(token);

        var trading212State = await trading212.GetTrading212DownloadState(token);
        var walletState = await wallets.GetWalletDownloadState(token);
        var priceState = await prices.GetPriceDownloadState(token);
        var today = PragueCalendar.Today(clock);

        var items = new List<SourceStatusItem>(Definitions.Count);

        foreach (var definition in Definitions)
        {
            var own = accounts.Where(account => definition.Platforms.Contains(account.Platform)).ToList();

            items.Add(new SourceStatusItem
            {
                Page = definition.Page,
                Accounts = own.ConvertAll(static account => account.Name),
                LastRun = runs
                    .Where(run => definition.Sources.Contains(run.Source))
                    .OrderByDescending(static run => run.Started)
                    .FirstOrDefault(),
                DataAsOf = own.Count == 0 ? null : own.Min(account => DataAsOf(account, uploaded, today)),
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
    /// An account entered by hand is current; another one is as of its last upload or download.
    /// </summary>
    private static DateOnly? DataAsOf(SourceAccount account, Dictionary<Guid, DateOnly> uploaded, DateOnly today)
    {
        if (account.Platform == Platform.Ibi)
            return today;

        return uploaded.TryGetValue(account.Id, out var day) ? day : null;
    }

    private sealed record SourceDefinition(ImportPage Page, IReadOnlyList<Platform> Platforms, IReadOnlyList<DataSource> Sources);

    private sealed record SourceAccount(Guid Id, Platform Platform, string Name);
}
