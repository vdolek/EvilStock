using System.Net;
using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.Benchmarks;
using EvilBrains.EvilStock.Business.Downloads;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Business.Shares;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using EvilBrains.EvilStock.Domain.Prices.Yahoo;
using EvilBrains.EvilStock.Domain.Users;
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
    IUserContext userContext,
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
            var audience = await this.ListAudience(token);
            var today = PragueCalendar.Today(clock);

            var firstDay = await Owned(dbContext.Transactions, allUsers: true).MinAsync(static transaction => (DateOnly?)transaction.Day, token);
            var cnbAssets = SourceAssets(targets, PriceSource.Cnb);
            var yahooAssets = SourceAssets(targets, PriceSource.Yahoo);

            var cnbRun = await this.Run(new PriceRun(DataSource.Cnb, started, CountsAssets: false, cnbAssets), audience, async report => await this.DownloadCnb(targets, today, report, token), token);
            var csuRun = await this.Run(new PriceRun(DataSource.Csu, clock.GetUtcNow().UtcDateTime, CountsAssets: false, []), audience, async report => await this.DownloadCsu(firstDay, report, token), token);
            var yahooDownload = new YahooDownload(targets, firstDay, today, started);
            var yahooRun = await this.Run(new PriceRun(DataSource.Yahoo, clock.GetUtcNow().UtcDateTime, CountsAssets: true, yahooAssets), audience, async report => await this.DownloadYahooSource(yahooDownload, report, token), token);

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

    /// <summary>
    /// The prices from Yahoo, then the splits they brought booked to employee shares, whose warnings the run keeps.
    /// </summary>
    private async Task DownloadYahooSource(YahooDownload download, PriceReport report, CancellationToken token)
    {
        await this.DownloadYahooAndBenchmarks(download.Targets, download.FirstDay, download.Today, report, token);
        await this.BookShareSplits(download.Started, report, token);
    }

    /// <summary>
    /// Books the stored splits of each employee shares stock to the portfolios holding it. The transactions are dated
    /// at the start of the download, so they ask for no further one.
    /// </summary>
    private async Task BookShareSplits(DateTime started, PriceReport report, CancellationToken token)
    {
        var holders = await Owned(dbContext.Portfolios, allUsers: true)
            .Where(portfolio => portfolio.Account!.Platform == Platform.EmployeeShares && dbContext.Splits.Any(split => split.AssetId == portfolio.Account.ShareAssetId))
            .Select(static portfolio => new ShareHolder(portfolio.Id, portfolio.UserId, portfolio.Account!.ShareAssetId!.Value, portfolio.Account.ShareAsset!.Symbol))
            .ToListAsync(token);

        foreach (var holder in holders)
        {
            using var user = userContext.Enter(holder.UserId);

            await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
            await locks.AcquireForTransaction(LockName.ShareEntry, token);

            var booking = await ShareSplits.Book(dbContext, holder.PortfolioId, holder.AssetId, started, token);

            await transaction.CommitAsync(token);

            // Only the run that first books a split says so.
            foreach (var split in booking.Added)
                report.WarnUser(holder.UserId, string.Create(CultureInfo.InvariantCulture, $"{holder.Symbol}: dělení akcií {split.Day:yyyy-MM-dd} v poměru {split.Ratio:0.######} se zapsalo; kusy zapsané už v počtech po dělení opravte"));

            foreach (var day in booking.LeftOut)
                report.WarnUser(holder.UserId, string.Create(CultureInfo.InvariantCulture, $"{holder.Symbol}: dělení akcií {day:yyyy-MM-dd} se nezapsalo, některý zapsaný prodej by neměl dost kusů"));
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

        return !await Owned(dbContext.ImportRuns, allUsers: true).AnyAsync(run => PriceSources.Runs.Contains(run.Source) && run.Started > since, token)
            || await this.ImportedSinceLastDownload(allUsers: true, token);
    }

    /// <summary>
    /// Whether an import or the user added transactions after the start of the last download that ran every source;
    /// the download asks for every user, a user's state for their own.
    /// </summary>
    private async Task<bool> ImportedSinceLastDownload(bool allUsers, CancellationToken token)
    {
        // Yahoo runs last; its run is saved once the download ends.
        var lastYahoo = await Owned(dbContext.ImportRuns, allUsers)
            .Where(static run => run.Source == DataSource.Yahoo)
            .MaxAsync(static run => (DateTime?)run.Started, token);

        var lastDownload = await Owned(dbContext.ImportRuns, allUsers)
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
        // An explicit join: a group by over the navigation is a subquery for each asset.
        var firstDays = await Owned(dbContext.Entries, allUsers)
            .Join(Owned(dbContext.Transactions, allUsers), static entry => entry.TransactionId, static transaction => transaction.Id, static (entry, transaction) => new { entry.AssetId, transaction.Day })
            .GroupBy(static entry => entry.AssetId)
            .Select(static group => new AssetFirstDay(group.Key, group.Min(static entry => entry.Day)))
            .ToListAsync(token);

        // The benchmark comparison needs a EUR rate on the day before the first transaction.
        if (firstDays.Count > 0)
            firstDays.Add(new AssetFirstDay(Asset.EurId, firstDays.Min(static first => first.Day).AddDays(-1)));

        // Each end of an asset's prices is one read of their key, where a group by reads every price.
        var ranges = await dbContext.Assets
            .Select(asset => new
            {
                asset.Id,
                First = dbContext.Prices.Where(price => price.AssetId == asset.Id).Min(static price => (DateOnly?)price.Day),
                Last = dbContext.Prices.Where(price => price.AssetId == asset.Id).Max(static price => (DateOnly?)price.Day),
            })
            .Where(static range => range.First != null)
            .ToListAsync(token);
        var stored = ranges.ConvertAll(static range => new StoredPriceRange(range.Id, range.First!.Value, range.Last!.Value));

        return PriceTargets.List(firstDays, stored, await this.ListPricedAssets(token));
    }

    private async Task<List<PricedAsset>> ListPricedAssets(CancellationToken token)
    {
        return await dbContext.Assets
            .Select(static asset => new PricedAsset(
                asset.Id,
                asset.QuoteAssetId,
                asset.PriceSource,
                asset.PriceSymbol,
                asset.Symbol,
                asset.Isin,
                asset.QuoteAsset == null ? null : asset.QuoteAsset.Symbol))
            .ToListAsync(token);
    }

    /// <summary>
    /// Who sees what: every user, the users who need each asset and the first day of each user.
    /// </summary>
    private async Task<PriceAudience> ListAudience(CancellationToken token)
    {
        var userIds = await dbContext.Users
            .OrderBy(static user => user.Created)
            .ThenBy(static user => user.Id)
            .Select(static user => user.Id)
            .ToListAsync(token);

        var holders = await Owned(dbContext.Entries, allUsers: true)
            .Select(static entry => new AssetHolder(entry.AssetId, entry.UserId))
            .Distinct()
            .ToListAsync(token);

        var firstDays = await Owned(dbContext.Transactions, allUsers: true)
            .GroupBy(static transaction => transaction.UserId)
            .Select(static group => new UserFirstDay(group.Key, group.Min(static transaction => transaction.Day)))
            .ToListAsync(token);

        return new PriceAudience(
            userIds,
            PriceTargets.Holders(holders, await this.ListPricedAssets(token)),
            firstDays.ToDictionary(static first => first.UserId, static first => first.Day));
    }

    private static List<Guid> SourceAssets(List<PriceTarget> targets, PriceSource source)
    {
        return targets
            .Where(target => target.Source == source)
            .Select(static target => target.AssetId)
            .ToList();
    }

    /// <summary>
    /// Runs one source and leaves its <see cref="ImportRun"/> with every user, holding what of it the user sees; it
    /// failed when nothing of it succeeded. Answers what the current user sees, or everything without a user.
    /// </summary>
    private async Task<PriceDownloadSourceItem> Run(PriceRun run, PriceAudience audience, Func<PriceReport, Task> download, CancellationToken token)
    {
        var report = new PriceReport { CountsAssets = run.CountsAssets };

        using var span = Spans.Source.StartActivity("Download prices of a source");

        span?.SetTag("source", run.Source.ToString());

        try
        {
            await download(report);
        }
        catch (Exception exception) when (!token.IsCancellationRequested)
        {
            // The other source still runs; the record keeps the type, never content.
            Spans.Fail(span, exception);
            logger.LogError(exception, "Prices from {Source} failed", run.Source);
            dbContext.ChangeTracker.Clear();
            report.Error = exception.GetType().Name;
            report.ErrorHttpStatus = SourceFailures.HttpStatus(exception);
        }

        await this.SaveRuns(run, report, audience, token);

        var all = report.For(run.Source, PriceViewer.Everything, run.Assets);

        span?.SetTag("new_rows", all.NewRows);
        logger.LogInformation("Prices from {Source} downloaded with {Outcome}: {NewRows} new rows, {WarningCount} warnings", run.Source, all.Outcome, all.NewRows, all.Warnings.Count);

        return userContext.UserIdOrDefault is { } current ? report.For(run.Source, audience.Viewer(current), run.Assets) : all;
    }

    /// <summary>
    /// Leaves the run with every user at once.
    /// </summary>
    private async Task SaveRuns(PriceRun run, PriceReport report, PriceAudience audience, CancellationToken token)
    {
        var finished = clock.GetUtcNow().UtcDateTime;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        foreach (var userId in audience.UserIds)
        {
            var viewer = audience.Viewer(userId);
            var item = report.For(run.Source, viewer, run.Assets);
            var joined = string.Join('\n', report.Warnings(viewer));

            using var user = userContext.Enter(userId);

            dbContext.ImportRuns.Add(new ImportRun
            {
                Source = run.Source,
                Started = run.Started,
                Finished = finished,
                Outcome = item.Outcome,
                NewRows = item.NewRows,
                Error = report.Error,
                HttpStatus = item.Outcome == ImportOutcome.Failed ? report.HttpStatus(viewer) : null,
                Warnings = joined.Length == 0 ? null : joined[..Math.Min(joined.Length, ImportRun.WarningsMaxLength - 1)],
            });

            await dbContext.SaveChangesAsync(token);
        }

        await transaction.CommitAsync(token);
    }

    private async Task DownloadCnb(List<PriceTarget> targets, DateOnly today, PriceReport report, CancellationToken token)
    {
        var currencies = targets.FindAll(static target => target.Source == PriceSource.Cnb);

        if (currencies.Count == 0)
            return;

        var rates = new List<CnbRate>();
        var failedYears = new List<int>();

        // One request a year covers every currency.
        for (var year = currencies.Min(static target => target.From).Year; year <= today.Year; year++)
        {
            try
            {
                rates.AddRange(await cnb.GetYearRates(year, token));
                report.GeneralSucceeded++;
            }
            catch (Exception exception) when (SourceFailures.Is(exception))
            {
                report.WarnYear(year, string.Create(CultureInfo.InvariantCulture, $"ČNB, rok {year}: {exception.GetType().Name}"), SourceFailures.HttpStatus(exception));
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

            if (report.GeneralSucceeded > 0 && !rates.Exists(rate => string.Equals(rate.CurrencyCode, code, StringComparison.Ordinal)))
                report.Warn(currency.AssetId, $"ČNB nevede kurz {code}");

            report.AddRows(currency.AssetId, await this.SavePrices(currency.AssetId, closes, token));
        }

        // The repo rates do not count: the run failed when no rate of a held currency came.
        var repo = await benchmarks.DownloadRepoRates(report.General, token);

        report.GeneralRows += repo.NewRows;
        report.GeneralHttpStatus = repo.HttpStatus;
    }

    private async Task DownloadYahoo(List<PriceTarget> targets, DateOnly today, PriceReport report, CancellationToken token)
    {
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
                    : await this.FindChart(target, report, token);
            }
            catch (Exception exception) when (SourceFailures.Is(exception))
            {
                report.Warn(target.AssetId, $"{target.PriceSymbol ?? target.Symbol}: {exception.GetType().Name}", SourceFailures.HttpStatus(exception));

                continue;
            }

            if (chart is null)
                continue;

            if (!string.Equals(chart.Currency, target.QuoteSymbol, StringComparison.Ordinal))
            {
                report.Warn(target.AssetId, $"{target.PriceSymbol}: cena v {chart.Currency}, aktivum se oceňuje v {target.QuoteSymbol}; nic se neuložilo");

                continue;
            }

            // The pieces change only by a transaction of the account.
            foreach (var split in chart.Splits.Where(split => split.Day >= target.From).DistinctBy(static split => split.Day))
                report.Warn(target.AssetId, string.Create(CultureInfo.InvariantCulture, $"{target.PriceSymbol ?? target.Symbol}: dělení akcií {split.Day:yyyy-MM-dd} v poměru {split.Ratio:0.######}"));

            var savedDays = await this.SavePrices(target.AssetId, chart.Closes.Where(close => close.Day >= target.From && close.Day <= today).ToList(), token);
            var newSplit = await this.SaveSplits(target.AssetId, chart.Splits, token);

            report.AddRows(target.AssetId, savedDays);
            this.splitsChanged |= newSplit || (savedDays > 0 && !priced.Contains(target.AssetId));
            await this.SaveName(target.AssetId, chart.Name, token);
            report.Priced(target.AssetId);
        }
    }

    /// <summary>
    /// The held assets, then the benchmark funds once a transaction needs them.
    /// </summary>
    private async Task DownloadYahooAndBenchmarks(List<PriceTarget> targets, DateOnly? firstDay, DateOnly today, PriceReport report, CancellationToken token)
    {
        await this.DownloadYahoo(targets, today, report, token);

        if (firstDay is not { } first)
            return;

        // The benchmark funds count only for a user who holds no asset priced from Yahoo.
        var prices = await benchmarks.DownloadPrices(first, today, report.General, token);

        report.GeneralRows += prices.NewRows;
        report.GeneralSucceeded = prices.Succeeded;
        report.GeneralHttpStatus = prices.HttpStatus;
    }

    /// <summary>
    /// The consumer price index, once a transaction needs it.
    /// </summary>
    private async Task DownloadCsu(DateOnly? firstDay, PriceReport report, CancellationToken token)
    {
        if (firstDay is null)
            return;

        var inflation = await benchmarks.DownloadInflation(token);

        report.GeneralRows = inflation.NewRows;
        report.GeneralSucceeded = inflation.Succeeded;
    }

    /// <summary>
    /// The chart of the first candidate symbol in the asset's currency with a close, whose symbol the asset keeps;
    /// without one, a warning and <see langword="null"/>. Any failure but an unknown symbol ends the search unsaved.
    /// </summary>
    private async Task<PriceChart?> FindChart(PriceTarget target, PriceReport report, CancellationToken token)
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

        report.Warn(target.AssetId, $"{target.Symbol}: Yahoo symbol v {target.QuoteSymbol} nenašlo");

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

    private sealed record PriceRun(DataSource Source, DateTime Started, bool CountsAssets, List<Guid> Assets);

    private sealed record UserFirstDay(Guid UserId, DateOnly Day);

    private static IQueryable<T> Owned<T>(IQueryable<T> rows, bool allUsers)
        where T : class
    {
        return allUsers ? rows.IgnoreQueryFilters([ApplicationDbContext.UserFilter]) : rows;
    }

    private sealed record ShareHolder(Guid PortfolioId, Guid UserId, Guid AssetId, string Symbol);

    private sealed record YahooDownload(List<PriceTarget> Targets, DateOnly? FirstDay, DateOnly Today, DateTime Started);
}
