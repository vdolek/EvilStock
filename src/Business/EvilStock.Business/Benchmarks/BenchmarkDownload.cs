namespace EvilBrains.EvilStock.Business.Benchmarks;

/// <summary>
/// The days added, the requests that succeeded, and the HTTP status of the first that failed with one.
/// </summary>
internal sealed record BenchmarkDownload(int NewRows, int Succeeded, int? HttpStatus = null);
