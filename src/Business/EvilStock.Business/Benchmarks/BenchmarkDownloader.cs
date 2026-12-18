using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Business.Prices.Csu;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Prices;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Benchmarks;

/// <summary>
/// Downloads the values of the benchmarks into <see cref="BenchmarkValue"/>.
/// </summary>
internal sealed class BenchmarkDownloader(ApplicationDbContext dbContext, ICnbClient cnb, ICsuClient csu, IYahooClient yahoo)
{
    // A late correction of a source lands in the days already stored.
    private const int OverlapDays = 7;

    /// <summary>
    /// The EUR closes of the benchmark funds, from the last stored day, or from <paramref name="firstDay"/> where nothing
    /// is stored before it, less the overlap. A close in another currency is not stored.
    /// </summary>
    public async Task<BenchmarkDownload> DownloadPrices(DateOnly firstDay, DateOnly today, List<string> warnings, CancellationToken token)
    {
        // The comparison starts from the close of the day before the first transaction.
        var needed = firstDay.AddDays(-1);
        var ranges = await dbContext.BenchmarkValues
            .Where(static value => BenchmarkSymbols.Priced.Contains(value.Benchmark))
            .GroupBy(static value => value.Benchmark)
            .Select(static group => new StoredBenchmarkRange(group.Key, group.Min(static value => value.Day), group.Max(static value => value.Day)))
            .ToDictionaryAsync(static range => range.Benchmark, token);
        var newRows = 0;
        var succeeded = 0;

        foreach (var benchmark in BenchmarkSymbols.Priced)
        {
            var symbol = BenchmarkSymbols.YahooOrDefault(benchmark)!;
            var from = ranges.TryGetValue(benchmark, out var range) && range.First <= needed ? range.Last.AddDays(-OverlapDays) : firstDay.AddDays(-OverlapDays);
            PriceChart chart;

            try
            {
                chart = await yahoo.GetChart(symbol, from, token);
            }
            catch (Exception exception) when (SourceFailures.Is(exception))
            {
                warnings.Add($"{symbol}: {exception.GetType().Name}");

                continue;
            }

            if (!string.Equals(chart.Currency, BenchmarkSymbols.Currency, StringComparison.Ordinal))
            {
                warnings.Add($"{symbol}: cena v {chart.Currency}, srovnání počítá s {BenchmarkSymbols.Currency}; nic se neuložilo");

                continue;
            }

            newRows += await this.Save(benchmark, chart.Closes.Where(close => close.Day >= from && close.Day <= today).ToArray(), token);
            succeeded++;
        }

        return new BenchmarkDownload(newRows, succeeded);
    }

    /// <summary>
    /// The monthly changes of the consumer price index; a failure of the source is thrown.
    /// </summary>
    public async Task<BenchmarkDownload> DownloadInflation(CancellationToken token)
    {
        var changes = await csu.GetInflation(token);

        return new BenchmarkDownload(await this.Save(Benchmark.CzechInflation, changes, token), 1);
    }

    /// <summary>
    /// The repo rates of the ČNB; a failure of the source is a warning.
    /// </summary>
    public async Task<BenchmarkDownload> DownloadRepoRates(List<string> warnings, CancellationToken token)
    {
        IReadOnlyList<DayClose> rates;

        try
        {
            rates = await cnb.GetRepoRates(token);
        }
        catch (Exception exception) when (SourceFailures.Is(exception))
        {
            warnings.Add($"ČNB, repo sazba: {exception.GetType().Name}");

            return new BenchmarkDownload(0, 0);
        }

        return new BenchmarkDownload(await this.Save(Benchmark.SavingsAccount, rates, token), 1);
    }

    /// <summary>
    /// Writes the days whose value differs from the stored one; answers how many days had none.
    /// </summary>
    private async Task<int> Save(Benchmark benchmark, IReadOnlyList<DayClose> values, CancellationToken token)
    {
        // A day keeps its last value.
        var byDay = values
            .GroupBy(static value => value.Day)
            .ToDictionary(static group => group.Key, static group => group.Last().Close);

        if (byDay.Count == 0)
            return 0;

        var first = byDay.Keys.Min();
        var last = byDay.Keys.Max();
        var stored = await dbContext.BenchmarkValues
            .Where(value => value.Benchmark == benchmark && value.Day >= first && value.Day <= last)
            .ToDictionaryAsync(static value => value.Day, static value => value.Value, token);
        var changed = byDay
            .Where(pair => !stored.TryGetValue(pair.Key, out var value) || value != pair.Value)
            .ToList();

        if (changed.Count == 0)
            return 0;

        var days = changed.ConvertAll(static pair => pair.Key);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        await dbContext.BenchmarkValues
            .Where(value => value.Benchmark == benchmark && days.Contains(value.Day))
            .ExecuteDeleteAsync(token);

        dbContext.BenchmarkValues.AddRange(changed.Select(pair => new BenchmarkValue { Benchmark = benchmark, Day = pair.Key, Value = pair.Value }));
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        dbContext.ChangeTracker.Clear();

        return changed.Count(pair => !stored.ContainsKey(pair.Key));
    }

    private sealed record StoredBenchmarkRange(Benchmark Benchmark, DateOnly First, DateOnly Last);
}
