using System.Net;
using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.Benchmarks;
using EvilBrains.EvilStock.Business.Downloads;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using EvilBrains.EvilStock.Domain.Prices.Yahoo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Prices;

internal sealed class PriceDownloadService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    ICnbClient cnb,
    IYahooClient yahoo,
    IBenchmarkDownloader benchmarks,
    ITrading212DownloadSignal trading212Downloads,
    IOptions<DownloadOptions> options,
    TimeProvider clock,
    ILogger<PriceDownloadService> logger) : IPriceDownloadService
{
    private static readonly Dictionary<DataSource, PriceSource> AssetSources = new()
    {
        [DataSource.Cnb] = PriceSource.Cnb,
        [DataSource.Yahoo] = PriceSource.Yahoo,
    };

    private bool splitsChanged;

    public async Task<PriceDownloadItem> DownloadPrices(PriceDownloadTrigger trigger, CancellationToken token)
    {
        return await LockedDownload.Run(locks, LockName.PriceDownload, trigger == PriceDownloadTrigger.Scheduled, this.IsDue, this.Download, logger, token)
            ?? new PriceDownloadItem { Skipped = true, Sources = [] };
    }

    private async Task<PriceDownloadItem> Download(CancellationToken token)
    {
        using var span = Spans.Source.StartActivity("Price download");

        try
        {
            // The first run starts before the assets are listed, so an import committed after that stays pending.
            var started = clock.GetUtcNow().UtcDateTime;
            var targets = await this.ListTargets(allUsers: true, token);
            var today = PragueCalendar.Today(clock);

            var firstDay = await Owned(dbContext.Transactions, allUsers: true).MinAsync(static transaction => (DateOnly?)transaction.Day, token);

            var cnbRun = await this.Run(DataSource.Cnb, started, async warnings => await this.DownloadCnb(targets, today, warnings, token), token);
            var csuRun = await this.Run(DataSource.Csu, clock.GetUtcNow().UtcDateTime, async _ => await this.DownloadCsu(firstDay, token), token);
            var yahooRun = await this.Run(DataSource.Yahoo, clock.GetUtcNow().UtcDateTime, async warnings => await this.DownloadYahooAndBenchmarks(targets, firstDay, today, warnings, token), token);

            // Trading 212 books a new split, and compares its pieces once its assets have prices; it reads the saved run.
            if (this.splitsChanged)
                trading212Downloads.Request(userId: null);

            return new PriceDownloadItem { Skipped = false, Sources = [cnbRun, csuRun, yahooRun] };
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            Spans.Fail(span, exception);

            throw;
        }
    }

    public async Task<PriceDownloadStateItem> GetPriceDownloadState(CancellationToken token)
    {
        var targets = await this.ListTargets(allUsers: false, token);
        var sources = new List<PriceSourceStateItem>();

        foreach (var source in PriceSources.Runs)
        {
            var lastRun = await dbContext.ImportRuns
                .Where(run => run.Source == source)
                .OrderByDescending(static run => run.Started)
                .ThenByDescending(static run => run.Id)
                .Select(ImportRunItems.FromRun)
                .FirstOrDefaultAsync(token);

            sources.Add(new PriceSourceStateItem
            {
                Source = source,
                AssetCount = AssetSources.TryGetValue(source, out var priceSource) ? targets.Count(target => target.Source == priceSource) : 0,
                BenchmarkCount = source == DataSource.Yahoo ? BenchmarkSymbols.Priced.Count : 1,
                LastRun = lastRun,
            });
        }

        var settings = options.Value;
        var lastStarted = sources.Max(static item => item.LastRun?.Started);

        return new PriceDownloadStateItem
        {
            Sources = sources,
            IntervalMinutes = settings.Enabled ? (int)settings.Interval.TotalMinutes : null,
            NextDownload = settings.Enabled ? lastStarted + settings.Interval : null,
            Pending = settings.Enabled && await this.ImportedSinceLastDownload(allUsers: false, token),
        };
    }

    /// <summary>
    /// Whether the last download of any instance and trigger started an interval ago, or an import added transactions
    /// since the last download started.
    /// </summary>
    private async Task<bool> IsDue(CancellationToken token)
    {
        var since = clock.GetUtcNow().UtcDateTime - options.Value.Interval;

        return !await dbContext.ImportRuns.AnyAsync(run => PriceSources.Runs.Contains(run.Source) && run.Started > since, token)
            || await this.ImportedSinceLastDownload(allUsers: true, token);
    }

    /// <summary>
    /// Whether an import or the user added transactions after the start of the last download that ran every source;
    /// the download asks for every user, a user's state for their own.
    /// </summary>
    private async Task<bool> ImportedSinceLastDownload(bool allUsers, CancellationToken token)
    {
        // Yahoo runs last; its run is saved once the download ends.
        var lastYahoo = await dbContext.ImportRuns
            .Where(static run => run.Source == DataSource.Yahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        var lastDownload = await dbContext.ImportRuns
            .Where(run => run.Source == DataSource.Cnb && run.Started <= lastYahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        // A transaction entered by hand into an employee shares account has no run; its Created is the end of its commit.
        return await Owned(dbContext.ImportRuns, allUsers).AnyAsync(run => !PriceSources.Runs.Contains(run.Source) && run.NewRows > 0 && run.Deleted == null && (lastDownload == null || run.Finished > lastDownload), token)
            || await Owned(dbContext.Transactions, allUsers).AnyAsync(transaction => transaction.Portfolio!.Account!.Platform == Platform.EmployeeShares && (lastDownload == null || transaction.Created > lastDownload), token);
    }

    /// <summary>
    /// The assets to price: the download prices those of every user, a user's state counts their own.
    /// </summary>
    private async Task<List<PriceTarget>> ListTargets(bool allUsers, CancellationToken token)
    {
        var firstDays = await Owned(dbContext.Entries, allUsers)
            .GroupBy(static entry => entry.AssetId)
            .Select(static group => new AssetFirstDay(group.Key, group.Min(static entry => entry.Transaction!.Day)))
            .ToListAsync(token);

        // The benchmark comparison needs a EUR rate on the day before the first transaction.
        if (firstDays.Count > 0)
            firstDays.Add(new AssetFirstDay(Asset.EurId, firstDays.Min(static first => first.Day).AddDays(-1)));

        var stored = await dbContext.Prices
            .GroupBy(static price => price.AssetId)
            .Select(static group => new StoredPriceRange(group.Key, group.Min(static price => price.Day), group.Max(static price => price.Day)))
            .ToListAsync(token);

        var assets = await dbContext.Assets
            .Select(static asset => new PricedAsset(
                asset.Id,
                asset.QuoteAssetId,
                asset.PriceSource,
                asset.PriceSymbol,
                asset.Symbol,
                asset.Isin,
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

        using var span = Spans.Source.StartActivity("Download prices of a source");

        span?.SetTag("source", source.ToString());

        try
        {
            (newRows, succeeded) = await download(warnings);
            span?.SetTag("new_rows", newRows);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            // The other source still runs; the record keeps the type, never content.
            Spans.Fail(span, exception);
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
        var failedYears = new List<int>();
        var succeeded = 0;

        // One request a year covers every currency.
        for (var year = currencies.Min(static target => target.From).Year; year <= today.Year; year++)
        {
            try
            {
                rates.AddRange(await cnb.GetYearRates(year, token));
                succeeded++;
            }
            catch (Exception exception) when (SourceFailures.Is(exception))
            {
                warnings.Add(string.Create(CultureInfo.InvariantCulture, $"ČNB, rok {year}: {exception.GetType().Name}"));
                failedYears.Add(year);
            }
        }

        var currencyIds = currencies.ConvertAll(static currency => currency.AssetId);
        var storedRanges = await dbContext.Prices
            .Where(price => currencyIds.Contains(price.AssetId))
            .GroupBy(static price => price.AssetId)
            .Select(static group => new StoredPriceRange(group.Key, group.Min(static price => price.Day), group.Max(static price => price.Day)))
            .ToListAsync(token);
        var stored = storedRanges.ToDictionary(static range => range.AssetId);
        var newRows = 0;

        foreach (var currency in currencies)
        {
            var code = currency.PriceSymbol ?? currency.Symbol;
            var range = stored.GetValueOrDefault(currency.AssetId);
            var closes = rates
                .Where(rate => string.Equals(rate.CurrencyCode, code, StringComparison.Ordinal)
                    && rate.Day >= currency.From
                    && rate.Day <= today
                    && CnbRates.IsStored(rate.Day, failedYears, currency.From, range))
                .Select(static rate => new DayClose(rate.Day, rate.Rate))
                .ToList();

            if (succeeded > 0 && !rates.Exists(rate => string.Equals(rate.CurrencyCode, code, StringComparison.Ordinal)))
                warnings.Add($"ČNB nevede kurz {code}");

            newRows += await this.SavePrices(currency.AssetId, closes, token);
        }

        var repo = await benchmarks.DownloadRepoRates(warnings, token);

        // The repo rates do not count: the run failed when no rate of a held currency came.
        return new SourceDownload(newRows + repo.NewRows, succeeded);
    }

    private async Task<SourceDownload> DownloadYahoo(List<PriceTarget> targets, DateOnly today, List<string> warnings, CancellationToken token)
    {
        var newRows = 0;
        var succeeded = 0;
        var yahooTargets = targets.Where(static target => target.Source == PriceSource.Yahoo).ToList();
        var yahooIds = yahooTargets.ConvertAll(static target => target.AssetId);
        var priced = (await dbContext.Prices
            .Where(price => yahooIds.Contains(price.AssetId))
            .Select(static price => price.AssetId)
            .Distinct()
            .ToListAsync(token))
            .ToHashSet();
        // One request at a time.
        foreach (var target in yahooTargets)
        {
            PriceChart? chart;

            try
            {
                chart = target.PriceSymbol is { } symbol
                    ? await yahoo.GetChart(symbol, target.From, token)
                    : await this.FindChart(target, warnings, token);
            }
            catch (Exception exception) when (SourceFailures.Is(exception))
            {
                warnings.Add($"{target.PriceSymbol ?? target.Symbol}: {exception.GetType().Name}");

                continue;
            }

            if (chart is null)
                continue;

            if (!string.Equals(chart.Currency, target.QuoteSymbol, StringComparison.Ordinal))
            {
                warnings.Add($"{target.PriceSymbol}: cena v {chart.Currency}, aktivum se oceňuje v {target.QuoteSymbol}; nic se neuložilo");

                continue;
            }

            // The pieces change only by a transaction of the account.
            foreach (var split in chart.Splits.Where(split => split.Day >= target.From).DistinctBy(static split => split.Day))
                warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{target.PriceSymbol ?? target.Symbol}: dělení akcií {split.Day:yyyy-MM-dd} v poměru {split.Ratio:0.######}"));

            var savedDays = await this.SavePrices(target.AssetId, chart.Closes.Where(close => close.Day >= target.From && close.Day <= today).ToList(), token);
            var newSplit = await this.SaveSplits(target.AssetId, chart.Splits, token);

            newRows += savedDays;
            this.splitsChanged |= newSplit || (savedDays > 0 && !priced.Contains(target.AssetId));
            await this.SaveName(target.AssetId, chart.Name, token);
            succeeded++;
        }

        return new SourceDownload(newRows, succeeded);
    }

    /// <summary>
    /// The held assets, then the benchmark funds once a transaction needs them.
    /// </summary>
    private async Task<SourceDownload> DownloadYahooAndBenchmarks(List<PriceTarget> targets, DateOnly? firstDay, DateOnly today, List<string> warnings, CancellationToken token)
    {
        var assets = await this.DownloadYahoo(targets, today, warnings, token);

        if (firstDay is not { } first)
            return assets;

        var prices = await benchmarks.DownloadPrices(first, today, warnings, token);

        // The benchmark funds count only where no held asset is priced from Yahoo.
        var succeeded = targets.Exists(static target => target.Source == PriceSource.Yahoo) ? assets.Succeeded : prices.Succeeded;

        return new SourceDownload(assets.NewRows + prices.NewRows, succeeded);
    }

    /// <summary>
    /// The consumer price index, once a transaction needs it.
    /// </summary>
    private async Task<SourceDownload> DownloadCsu(DateOnly? firstDay, CancellationToken token)
    {
        if (firstDay is null)
            return new SourceDownload(0, 0);

        var inflation = await benchmarks.DownloadInflation(token);

        return new SourceDownload(inflation.NewRows, inflation.Succeeded);
    }

    /// <summary>
    /// The chart of the first candidate symbol in the asset's currency with a close, whose symbol the asset keeps;
    /// without one, a warning and <see langword="null"/>. Any failure but an unknown symbol ends the search unsaved.
    /// </summary>
    private async Task<PriceChart?> FindChart(PriceTarget target, List<string> warnings, CancellationToken token)
    {
        var offers = target.Isin is { } isin ? await yahoo.SearchIsin(isin, token) : [];

        foreach (var candidate in YahooSymbols.Candidates(target.Symbol, offers).Where(static candidate => candidate.Length <= Asset.SymbolMaxLength))
        {
            PriceChart chart;

            try
            {
                chart = await yahoo.GetChart(candidate, target.From, token);
            }
            catch (HttpRequestException exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                continue;
            }

            if (!string.Equals(chart.Currency, target.QuoteSymbol, StringComparison.Ordinal) || chart.Closes.Count == 0)
                continue;

            await dbContext.Assets
                .Where(asset => asset.Id == target.AssetId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static asset => asset.PriceSymbol, candidate), token);

            return chart;
        }

        warnings.Add($"{target.Symbol}: Yahoo symbol v {target.QuoteSymbol} nenašlo");

        return null;
    }

    /// <summary>
    /// Keeps the name the source gives; an answer without one leaves the stored name.
    /// </summary>
    private async Task SaveName(Guid assetId, string? name, CancellationToken token)
    {
        if (name is null)
            return;

        await dbContext.Assets
            .Where(asset => asset.Id == assetId && asset.Name != name)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static asset => asset.Name, name), token);
    }

    /// <summary>
    /// Overwrites the asset's splits of the given days; answers whether a day had none.
    /// </summary>
    private async Task<bool> SaveSplits(Guid assetId, IReadOnlyList<StockSplit> splits, CancellationToken token)
    {
        if (splits.Count == 0)
            return false;

        var days = splits
            .Select(static split => split.Day)
            .Distinct()
            .ToList();

        var storedDays = await dbContext.Splits.CountAsync(split => split.AssetId == assetId && days.Contains(split.Day), token);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        await dbContext.Splits
            .Where(split => split.AssetId == assetId && days.Contains(split.Day))
            .ExecuteDeleteAsync(token);

        // One split a day; the source may repeat one.
        dbContext.Splits.AddRange(splits
            .GroupBy(static split => split.Day)
            .Select(group => new Split { AssetId = assetId, Day = group.Key, Ratio = group.Last().Ratio }));
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        dbContext.ChangeTracker.Clear();

        return storedDays < days.Count;
    }

    /// <summary>
    /// Overwrites the asset's rows of the given days; answers how many days had none.
    /// </summary>
    private async Task<int> SavePrices(Guid assetId, List<DayClose> closes, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // A day keeps its last close.
        closes = closes
            .GroupBy(static close => close.Day)
            .Select(static group => group.Last())
            .ToList();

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

    private static IQueryable<T> Owned<T>(IQueryable<T> rows, bool allUsers)
        where T : class
    {
        return allUsers ? rows.IgnoreQueryFilters([ApplicationDbContext.UserFilter]) : rows;
    }
}
