namespace EvilBrains.EvilStock.Business.Benchmarks;

internal interface IBenchmarkDownloader
{
    /// <summary>
    /// The EUR closes of the benchmark funds, from the last stored day, or from <paramref name="firstDay"/> where nothing
    /// is stored before it, less the overlap. A close in another currency is not stored.
    /// </summary>
    public Task<BenchmarkDownload> DownloadPrices(DateOnly firstDay, DateOnly today, List<string> warnings, CancellationToken token);

    /// <summary>
    /// The monthly changes of the consumer price index; a failure of the source is thrown.
    /// </summary>
    public Task<BenchmarkDownload> DownloadInflation(CancellationToken token);

    /// <summary>
    /// The repo rates of the ČNB; a failure of the source is a warning.
    /// </summary>
    public Task<BenchmarkDownload> DownloadRepoRates(List<string> warnings, CancellationToken token);
}
