using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Prices;

internal sealed class PriceDownloadService(
    ApplicationDbContext dbContext,
    ICnbClient cnb,
    IYahooClient yahoo,
    TimeProvider clock,
    ILogger<PriceDownloadService> logger) : IPriceDownloadService
{
    /// <summary>
    /// The advisory lock every instance takes before downloading.
    /// </summary>
    public const long LockKey = 0x4576696C53746B50;

    // A late correction of a source lands in the days already stored.
    private const int OverlapDays = 7;

    // A fund, its currency, the koruna.
    private const int MaxQuoteDepth = 3;

    private static readonly TimeSpan MinPause = TimeSpan.FromMinutes(1);

    private static readonly TimeSpan RunRetention = TimeSpan.FromDays(90);

    public async Task<PriceDownloadItem> DownloadPrices(CancellationToken token)
    {
        // The advisory lock belongs to the session, so one connection holds it from the try to the unlock.
        await dbContext.Database.OpenConnectionAsync(token);

        try
        {
            var locked = await dbContext.Database
                .SqlQuery<bool>($"SELECT pg_try_advisory_lock({LockKey}) AS \"Value\"")
                .SingleAsync(token);

            if (!locked)
            {
                logger.LogInformation("Price download skipped: another instance is downloading");

                return new PriceDownloadItem { Skipped = true, Sources = [] };
            }

            try
            {
                var now = clock.GetUtcNow().UtcDateTime;

                // Replicas and repeated calls download once a minute at most.
                if (await dbContext.ImportRuns.AnyAsync(run => run.Source <= DataSource.Yahoo && run.Started > now - MinPause, token))
                {
                    logger.LogInformation("Price download skipped: the last one ran less than a minute ago");

                    return new PriceDownloadItem { Skipped = true, Sources = [] };
                }

                await dbContext.ImportRuns
                    .Where(run => run.Source <= DataSource.Yahoo && run.Started < now - RunRetention)
                    .ExecuteDeleteAsync(token);

                var targets = await this.ListTargets(token);
                var today = PragueCalendar.Today(clock);

                var cnbRun = await this.Run(DataSource.Cnb, async warnings => await this.DownloadCnb(targets, today, warnings, token), token);
                var yahooRun = await this.Run(DataSource.Yahoo, async warnings => await this.DownloadYahoo(targets, today, warnings, token), token);

                return new PriceDownloadItem { Skipped = false, Sources = [cnbRun, yahooRun] };
            }
            finally
            {
                await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({LockKey})", CancellationToken.None);
            }
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }

    private static bool IsSourceFailure(Exception exception)
    {
        // An unreachable or slow source, or an answer of another shape.
        return exception is HttpRequestException
            or TaskCanceledException { InnerException: TimeoutException }
            or JsonException
            or KeyNotFoundException
            or InvalidOperationException
            or FormatException
            or IndexOutOfRangeException
            or ArgumentException
            or OverflowException;
    }

    /// <summary>
    /// Every asset with an entry and every quote asset of one, each from its last stored day, or from its first entry
    /// where nothing is stored that far back, less the overlap.
    /// </summary>
    private async Task<List<PriceTarget>> ListTargets(CancellationToken token)
    {
        var firstDays = await dbContext.Entries
            .GroupBy(static entry => entry.AssetId)
            .Select(static group => new { AssetId = group.Key, Day = group.Min(static entry => entry.Transaction!.Day) })
            .ToListAsync(token);

        var stored = await dbContext.Prices
            .GroupBy(static price => price.AssetId)
            .Select(static group => new { AssetId = group.Key, First = group.Min(static price => price.Day), Last = group.Max(static price => price.Day) })
            .ToDictionaryAsync(static range => range.AssetId, token);

        var assets = await dbContext.Assets
            .Select(static asset => new { asset.Id, asset.QuoteAssetId, asset.PriceSource, PriceSymbol = asset.PriceSymbol ?? asset.Symbol, QuoteSymbol = asset.QuoteAsset == null ? null : asset.QuoteAsset.Symbol })
            .ToDictionaryAsync(static asset => asset.Id, token);

        var needed = new Dictionary<Guid, DateOnly>();

        foreach (var first in firstDays)
        {
            Guid? assetId = first.AssetId;

            for (var depth = 0; depth < MaxQuoteDepth && assetId is { } current; depth++, assetId = assets[current].QuoteAssetId)
                needed[current] = needed.TryGetValue(current, out var day) && day < first.Day ? day : first.Day;
        }

        return
        [
            .. needed
                .Where(pair => assets[pair.Key].PriceSource != PriceSource.None)
                .Select(pair =>
                {
                    var asset = assets[pair.Key];

                    // History missing before the first stored day is downloaded whole.
                    var from = stored.TryGetValue(pair.Key, out var range) && range.First <= pair.Value ? range.Last : pair.Value;

                    return new PriceTarget(asset.Id, asset.PriceSource, asset.PriceSymbol, asset.QuoteSymbol, from.AddDays(-OverlapDays));
                })
                .OrderBy(static target => target.PriceSymbol, StringComparer.Ordinal),
        ];
    }

    /// <summary>
    /// Runs one source and leaves its <see cref="ImportRun"/>; it failed when nothing of it succeeded.
    /// </summary>
    private async Task<PriceDownloadSourceItem> Run(DataSource source, Func<List<string>, Task<(int NewRows, int Succeeded)>> download, CancellationToken token)
    {
        var started = clock.GetUtcNow().UtcDateTime;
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

    private async Task<(int NewRows, int Succeeded)> DownloadCnb(List<PriceTarget> targets, DateOnly today, List<string> warnings, CancellationToken token)
    {
        var currencies = targets.FindAll(static target => target.Source == PriceSource.Cnb);

        if (currencies.Count == 0)
            return (0, 0);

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

        return (newRows, succeeded);
    }

    private async Task<(int NewRows, int Succeeded)> DownloadYahoo(List<PriceTarget> targets, DateOnly today, List<string> warnings, CancellationToken token)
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

        return (newRows, succeeded);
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
}
