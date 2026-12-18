namespace EvilBrains.EvilStock.Business.Benchmarks;

/// <summary>
/// The days added, and the requests that succeeded.
/// </summary>
internal sealed record BenchmarkDownload(int NewRows, int Succeeded);
