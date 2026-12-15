using System.Net;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Trading212;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trading212;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Trading212;

internal sealed class Trading212DownloadService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    ITrading212Client client,
    Trading212Store store,
    Trading212DownloadSignal signal,
    PriceDownloadSignal priceDownloads,
    IOptions<Trading212Options> options,
    TimeProvider clock,
    ILogger<Trading212DownloadService> logger) : ITrading212DownloadService
{
    // A Pie's order fills its instruments within minutes; a younger fill waits, so the order is never split.
    private static readonly TimeSpan SettleTime = TimeSpan.FromMinutes(15);

    // Far beyond any account's history; a source that pages on is broken.
    private const int MaxPages = 10_000;

    public async Task DownloadTrading212(Trading212DownloadTrigger trigger, CancellationToken token)
    {
        if (!options.Value.Configured)
            return;

        // A scheduled check takes the lock only when due.
        if (trigger == Trading212DownloadTrigger.Scheduled && !await this.IsDue(token))
            return;

        await using var held = await locks.TryAcquire(LockName.Trading212Download, token);

        if (held is null)
        {
            logger.LogInformation("Trading 212 download skipped: another instance is downloading");

            return;
        }

        if (trigger == Trading212DownloadTrigger.Scheduled && !await this.IsDue(token))
            return;

        signal.MarkRunning(value: true);

        try
        {
            await this.Download(token);
        }
        finally
        {
            signal.MarkRunning(value: false);
        }
    }

    public Trading212DownloadRequestOutcome RequestTrading212Download()
    {
        if (!options.Value.Configured)
            return Trading212DownloadRequestOutcome.NotConfigured;

        signal.Request();

        return Trading212DownloadRequestOutcome.Requested;
    }

    public async Task<Trading212DownloadStateItem> GetTrading212DownloadState(CancellationToken token)
    {
        var settings = options.Value;

        var lastRun = await dbContext.ImportRuns
            .Where(static run => run.Source == DataSource.Trading212)
            .OrderByDescending(static run => run.Started)
            .ThenByDescending(static run => run.Id)
            .Select(ImportRunItems.FromRun)
            .FirstOrDefaultAsync(token);

        return new Trading212DownloadStateItem
        {
            Configured = settings.Configured,
            LastRun = lastRun,
            NextDownload = settings.Configured ? lastRun?.Started + settings.Interval : null,
            Running = signal.Running,
        };
    }

    private static bool IsSourceFailure(Exception exception)
    {
        // An unreachable or slow source, or an answer of another shape or out of the stored ranges.
        return exception is HttpRequestException
            or DbUpdateException
            or TaskCanceledException { InnerException: TimeoutException }
            or JsonException
            or FormatException
            or InvalidOperationException
            or KeyNotFoundException
            or ArgumentException
            or OverflowException
            or NullReferenceException;
    }

    private async Task<bool> IsDue(CancellationToken token)
    {
        var since = clock.GetUtcNow().UtcDateTime - options.Value.Interval;

        return !await dbContext.ImportRuns.AnyAsync(run => run.Source == DataSource.Trading212 && run.Started > since, token);
    }

    private async Task Download(CancellationToken token)
    {
        var started = clock.GetUtcNow().UtcDateTime;
        var settings = options.Value;
        var account = await store.FindAccount(settings.AccountName, token);
        var warnings = new List<string>();
        Trading212Saved saved;

        try
        {
            var known = account is null ? [] : await store.ListDedupeKeys(account.Id, token);
            var read = await this.Read(known, warnings, token);

            await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

            saved = await store.Save(account, read, started, warnings, token);

            await transaction.CommitAsync(token);
        }
        catch (Exception exception) when (IsSourceFailure(exception) && !token.IsCancellationRequested)
        {
            // The record keeps the type, never content.
            dbContext.ChangeTracker.Clear();
            dbContext.ImportRuns.Add(new ImportRun
            {
                Source = DataSource.Trading212,
                AccountId = account?.Id,
                Started = started,
                Finished = clock.GetUtcNow().UtcDateTime,
                Outcome = ImportOutcome.Failed,
                Error = exception.GetType().Name,
            });

            await dbContext.SaveChangesAsync(token);

            logger.LogWarning("Trading 212 download failed: {ExceptionType}", exception.GetType().Name);

            return;
        }

        // The run ends after the commit, so a price download that listed its assets before is not taken for one
        // that saw them.
        if (saved.NewRows > 0)
        {
            await dbContext.ImportRuns
                .Where(run => run.Id == saved.ImportRunId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Finished, clock.GetUtcNow().UtcDateTime), token);

            priceDownloads.Notify();
        }

        logger.LogInformation("Trading 212 download {ImportRunId}: {NewRows} new, {WarningCount} warnings", saved.ImportRunId, saved.NewRows, saved.WarningCount);
    }

    /// <summary>
    /// What the account reports, and the items of its histories not stored before, read from the newest until a page
    /// holds stored items and no others; an order never filled is left out.
    /// </summary>
    private async Task<Trading212Read> Read(HashSet<string> known, List<string> warnings, CancellationToken token)
    {
        var summary = await client.GetSummary(token);
        var pies = await this.ReadPies(warnings, token);
        var settled = clock.GetUtcNow() - SettleTime;

        var orders = await this.ReadHistory<Trading212OrderItem>(
            "orders",
            static item => item.Fill is { } fill ? $"order:{fill.Id.ToString(CultureInfo.InvariantCulture)}" : null,
            known,
            token);

        var dividends = await this.ReadHistory<Trading212Dividend>("dividends", static item => $"dividend:{item.Reference}", known, token);
        var transactions = await this.ReadHistory<Trading212CashTransaction>("transactions", static item => $"transaction:{item.Reference}", known, token);
        var positions = await client.ListPositions(token);

        return new Trading212Read(
            summary,
            pies,
            positions,
            [
                .. orders
                    .Where(item => !item.Known && item.Value.Fill!.FilledAt <= settled)
                    .DistinctBy(static item => item.Value.Fill!.Id),
            ],
            [
                .. dividends
                    .Where(static item => !item.Known)
                    .DistinctBy(static item => item.Value.Reference, StringComparer.Ordinal),
            ],
            [
                .. transactions
                    .Where(static item => !item.Known)
                    .DistinctBy(static item => item.Value.Reference, StringComparer.Ordinal),
            ],
            [.. transactions.Select(static item => item.Value)],
            orders.Exists(item => !item.Known && item.Value.Fill!.FilledAt > settled));
    }

    /// <summary>
    /// A history from the newest until a page holds stored items and no others; an item without a key is left out and
    /// does not end the reading.
    /// </summary>
    private async Task<List<Trading212Item<T>>> ReadHistory<T>(string kind, Func<T, string?> key, HashSet<string> known, CancellationToken token)
    {
        var items = new List<Trading212Item<T>>();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        string? next = null;

        do
        {
            if (next is not null && (!visited.Add(next) || visited.Count > MaxPages))
                throw new FormatException($"The {kind} history pages on without end.");

            var page = await client.GetHistoryPage(kind, next, token);
            var anyKeyed = false;
            var anyNew = false;

            foreach (var element in page.Items)
            {
                var value = Deserialize<T>(element);

                if (key(value) is not { } itemKey)
                    continue;

                var isKnown = known.Contains(itemKey);

                anyKeyed = true;
                anyNew |= !isKnown;
                items.Add(new Trading212Item<T>(value, element.GetRawText()) { Known = isKnown });
            }

            if (anyKeyed && !anyNew)
                break;

            next = page.NextPagePath;
        }
        while (next is not null);

        return items;
    }

    /// <summary>
    /// The Pies with their instruments; without them every trade stays outside Pies and the run says so.
    /// </summary>
    private async Task<List<Trading212PieDetail>?> ReadPies(List<string> warnings, CancellationToken token)
    {
        try
        {
            var pies = await client.ListPies(token);
            var details = new List<Trading212PieDetail>();

            foreach (var pie in pies)
                details.Add(await client.GetPie(pie.Id, token));

            return details;
        }
        catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            warnings.Add("Pies nejde načíst: klíč nemá oprávnění ke čtení Pies");

            return null;
        }
    }

    private static T Deserialize<T>(JsonElement element)
    {
        return element.Deserialize<T>(SourceJson.Options) ?? throw new JsonException("An item is empty.");
    }
}
