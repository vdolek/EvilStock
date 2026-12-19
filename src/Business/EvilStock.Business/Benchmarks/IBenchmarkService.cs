using EvilBrains.EvilStock.Domain.Benchmarks;

namespace EvilBrains.EvilStock.Business.Benchmarks;

public interface IBenchmarkService
{
    /// <summary>
    /// The selection, chosen as by the investment history, against the <paramref name="benchmarks"/> from the
    /// selection's first transaction without <paramref name="from"/>, to today in Prague without <paramref name="to"/>.
    /// </summary>
    public Task<BenchmarkComparisonResult> GetBenchmarkComparison(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly? to,
        IReadOnlyList<Benchmark> benchmarks,
        CancellationToken token);
}
