using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Prices;

internal sealed class PriceDownloadService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    ICnbClient cnb,
    IYahooClient yahoo,
    IOptions<DownloadOptions> options,
    TimeProvider clock,
    ILogger<PriceDownloadService> logger) : IPriceDownloadService
{
    public async Task<PriceDownloadItem> DownloadPrices(PriceDownloadTrigger trigger, CancellationToken token)
    {
        // A scheduled check takes the lock only when due, so a manual download rarely meets it.
        if (trigger == PriceDownloadTrigger.Scheduled && !await this.IsDue(token))
            return new PriceDownloadItem { Skipped = true, Sources = [] };

        await using var held = await locks.TryAcquire(LockName.PriceDownload, token);

        if (held is null)
        {
            logger.LogInformation("Price download skipped: another instance is downloading");

            return new PriceDownloadItem { Skipped = true, Sources = [] };
        }

        // Another instance may have finished a download since the check.
        if (trigger == PriceDownloadTrigger.Scheduled && !await this.IsDue(token))
            return new PriceDownloadItem { Skipped = true, Sources = [] };

        // The first run starts before the assets are listed, so an import committed after that stays pending.
        var started = clock.GetUtcNow().UtcDateTime;
        var targets = await this.ListTargets(token);
        var today = PragueCalendar.Today(clock);

        var cnbRun = await this.Run(DataSource.Cnb, started, async warnings => await this.DownloadCnb(targets, today, warnings, token), token);
        var yahooRun = await this.Run(DataSource.Yahoo, clock.GetUtcNow().UtcDateTime, async warnings => await this.DownloadYahoo(targets, today, warnings, token), token);

        return new PriceDownloadItem { Skipped = false, Sources = [cnbRun, yahooRun] };
    }

    public async Task<PriceDownloadStateItem> GetPriceDownloadState(CancellationToken token)
    {
        var targets = await this.ListTargets(token);
        var sources = new List<PriceSourceStateItem>();

        foreach (var (source, priceSource) in new[] { (DataSource.Cnb, PriceSource.Cnb), (DataSource.Yahoo, PriceSource.Yahoo) })
        {
            var lastRun = await dbContext.ImportRuns
                .Where(run => run.Source == source)
                .OrderByDescending(static run => run.Started)
                .ThenByDescending(static run => run.Id)
                .Select(ImportRunItems.FromRun)
                .FirstOrDefaultAsync(token);

            sources.Add(new PriceSourceStateItem { Source = source, AssetCount = targets.Count(target => target.Source == priceSource), LastRun = lastRun });
        }

        var settings = options.Value;
        var lastStarted = sources.Max(static item => item.LastRun?.Started);

        return new PriceDownloadStateItem
        {
            Sources = sources,
            IntervalMinutes = settings.Enabled ? (int)settings.Interval.TotalMinutes : null,
            NextDownload = settings.Enabled ? lastStarted + settings.Interval : null,
            Pending = settings.Enabled && await this.ImportedSinceLastDownload(token),
        };
    }

    /// <summary>
    /// Whether the last download of any instance and trigger started an interval ago, or an import added transactions
    /// since the last download started.
    /// </summary>
    private async Task<bool> IsDue(CancellationToken token)
    {
        var since = clock.GetUtcNow().UtcDateTime - options.Value.Interval;

        return !await dbContext.ImportRuns.AnyAsync(run => run.Source <= DataSource.Yahoo && run.Started > since, token)
            || await this.ImportedSinceLastDownload(token);
    }

    /// <summary>
    /// Whether an import added transactions after the start of the last download that ran every source.
    /// </summary>
    private async Task<bool> ImportedSinceLastDownload(CancellationToken token)
    {
        // Yahoo runs last; its run is saved once the download ends.
        var lastYahoo = await dbContext.ImportRuns
            .Where(static run => run.Source == DataSource.Yahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        var lastDownload = await dbContext.ImportRuns
            .Where(run => run.Source == DataSource.Cnb && run.Started <= lastYahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        return await dbContext.ImportRuns.AnyAsync(run => run.Source > DataSource.Yahoo && run.NewRows > 0 && run.Deleted == null && (lastDownload == null || run.Finished > lastDownload), token);
    }

    private static bool IsSourceFailure(Exception exception)
    {
        // An unreachable or slow source, or an answer of another shape; a null item of a list passes deserialization.
        return exception is HttpRequestException
            or TaskCanceledException { InnerException: TimeoutException }
            or JsonException
            or KeyNotFoundException
            or InvalidOperationException
            or FormatException
            or IndexOutOfRangeException
            or ArgumentException
            or OverflowException
            or NullReferenceException;
    }

    private async Task<List<PriceTarget>> ListTargets(CancellationToken token)
    {
        var firstDays = await dbContext.Entries
            .GroupBy(static entry => entry.AssetId)
            .Select(static group => new AssetFirstDay(group.Key, group.Min(static entry => entry.Transaction!.Day)))
            .ToListAsync(token);

        var stored = await dbContext.Prices
            .GroupBy(static price => price.AssetId)
            .Select(static group => new StoredPriceRange(group.Key, group.Min(static price => price.Day), group.Max(static price => price.Day)))
            .ToListAsync(token);

        var assets = await dbContext.Assets
            .Select(static asset => new PricedAsset(
                asset.Id,
                asset.QuoteAssetId,
                asset.PriceSource,
                asset.PriceSymbol ?? asset.Symbol,
                asset.QuoteAsset == null ? null : asset.QuoteAsset.Symbol))
            .ToListAsync(token);

        return PriceTargets.List(firstDays, stored, assets);
    }

    /// <summary>
    /// Runs one source and leaves its <see cref="ImportRun"/>; it failed when nothing of it succeeded.
    /// </summary>
    private async Task<PriceDownloadSourceItem> Run(DataSource source, DateTime started, Func<List<string>, Task<SourceDownload>> download, CancellationToken token)
    {
        var warnings = new List<string>();
        var (newRows, succeeded) = (0, 0);
        string? error = null;

        try
        {
            (newRows, succeeded) = await download(warnings);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            // The other source still runs; the record keeps the type, never content.
            logger.LogError(exception, "Prices from {Source} failed", source);
            dbContext.ChangeTracker.Clear();
            error = exception.GetType().Name;
        }

        var outcome = (warnings.Count, error) switch
        {
            (_, not null) => ImportOutcome.Failed,
            (0, _) => ImportOutcome.Succeeded,
            _ when succeeded == 0 => ImportOutcome.Failed,
            _ => ImportOutcome.SucceededWithWarnings,
        };
        var joined = string.Join('\n', warnings);

        dbContext.ImportRuns.Add(new ImportRun
        {
            Source = source,
            Started = started,
            Finished = clock.GetUtcNow().UtcDateTime,
            Outcome = outcome,
            NewRows = newRows,
            Error = error,
            Warnings = warnings.Count == 0 ? null : joined[..Math.Min(joined.Length, ImportRun.WarningsMaxLength - 1)],
        });

        await dbContext.SaveChangesAsync(token);

        logger.LogInformation("Prices from {Source} downloaded with {Outcome}: {NewRows} new rows, {WarningCount} warnings", source, outcome, newRows, warnings.Count);

        return new PriceDownloadSourceItem { Source = source, Outcome = outcome, NewRows = newRows, Warnings = error is null ? warnings : [.. warnings, error] };
    }

    private async Task<SourceDownload> DownloadCnb(List<PriceTarget> targets, DateOnly today, List<string> warnings, CancellationToken token)
    {
        var currencies = targets.FindAll(static target => target.Source == PriceSource.Cnb);

        if (currencies.Count == 0)
            return new SourceDownload(0, 0);

        var rates = new List<CnbRate>();
        var succeeded = 0;

        // One request a year covers every currency.
        for (var year = currencies.Min(static target => target.From).Year; year <= today.Year; year++)
        {
            try
            {
                rates.AddRange(await cnb.GetYearRates(year, token));
                succeeded++;
            }
            catch (Exception exception) when (IsSourceFailure(exception))
            {
                warnings.Add(string.Create(CultureInfo.InvariantCulture, $"ČNB, rok {year}: {exception.GetType().Name}"));
            }
        }

        var newRows = 0;

        foreach (var currency in currencies)
        {
            var closes = rates
                .Where(rate => string.Equals(rate.CurrencyCode, currency.PriceSymbol, StringComparison.Ordinal) && rate.Day >= currency.From && rate.Day <= today)
                .Select(static rate => new DayClose(rate.Day, rate.Rate))
                .ToList();

            if (succeeded > 0 && !rates.Exists(rate => string.Equals(rate.CurrencyCode, currency.PriceSymbol, StringComparison.Ordinal)))
                warnings.Add($"ČNB nevede kurz {currency.PriceSymbol}");

            newRows += await this.SavePrices(currency.AssetId, closes, protectBefore: null, token);
        }

        return new SourceDownload(newRows, succeeded);
    }

    private async Task<SourceDownload> DownloadYahoo(List<PriceTarget> targets, DateOnly today, List<string> warnings, CancellationToken token)
    {
        var newRows = 0;
        var succeeded = 0;

        // One request at a time.
        foreach (var target in targets.Where(static target => target.Source == PriceSource.Yahoo))
        {
            PriceChart chart;

            try
            {
                chart = await yahoo.GetChart(target.PriceSymbol, target.From, token);
            }
            catch (Exception exception) when (IsSourceFailure(exception))
            {
                warnings.Add($"{target.PriceSymbol}: {exception.GetType().Name}");

                continue;
            }

            if (!string.Equals(chart.Currency, target.QuoteSymbol, StringComparison.Ordinal))
            {
                warnings.Add($"{target.PriceSymbol}: cena v {chart.Currency}, aktivum se oceňuje v {target.QuoteSymbol}; nic se neuložilo");

                continue;
            }

            if (chart.SplitDay is { } splitDay)
                warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{target.PriceSymbol}: split {splitDay:yyyy-MM-dd}, uložené ceny před ním se nepřepisují; ověřit proti kusům"));

            newRows += await this.SavePrices(target.AssetId, [.. chart.Closes.Where(close => close.Day >= target.From && close.Day <= today)], chart.SplitDay, token);
            succeeded++;
        }

        return new SourceDownload(newRows, succeeded);
    }

    /// <summary>
    /// Overwrites the asset's rows of the given days, except a stored day before <paramref name="protectBefore"/>;
    /// answers how many days had none.
    /// </summary>
    private async Task<int> SavePrices(Guid assetId, List<DayClose> closes, DateOnly? protectBefore, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // Closes before a split come adjusted for it; a stored unadjusted one stays.
        if (protectBefore is { } splitDay)
        {
            var protectedDays = await dbContext.Prices
                .Where(price => price.AssetId == assetId && price.Day < splitDay)
                .Select(static price => price.Day)
                .ToHashSetAsync(token);

            closes = closes.FindAll(close => !protectedDays.Contains(close.Day));
        }

        // A day keeps its last close.
        closes =
        [
            .. closes
                .GroupBy(static close => close.Day)
                .Select(static group => group.Last()),
        ];

        if (closes.Count == 0)
            return 0;

        var days = closes.ConvertAll(static close => close.Day);

        var replaced = await dbContext.Prices
            .Where(price => price.AssetId == assetId && days.Contains(price.Day))
            .ExecuteDeleteAsync(token);

        dbContext.Prices.AddRange(closes.Select(close => new Price { AssetId = assetId, Day = close.Day, Close = close.Close }));
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        dbContext.ChangeTracker.Clear();

        return closes.Count - replaced;
    }

    /// <summary>
    /// The rows added, and the requests of the source that succeeded.
    /// </summary>
    private sealed record SourceDownload(int NewRows, int Succeeded);
}
