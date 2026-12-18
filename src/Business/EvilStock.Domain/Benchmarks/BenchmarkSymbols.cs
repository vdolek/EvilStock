using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// The symbols under which Yahoo Finance quotes the benchmarks it prices, in euros.
/// </summary>
public static class BenchmarkSymbols
{
    public const string Currency = "EUR";

    public static IReadOnlyList<Benchmark> Priced { get; } =
        [Benchmark.Sp500, Benchmark.MsciWorld, Benchmark.MsciAcwi, Benchmark.Nasdaq100, Benchmark.Bitcoin];

    /// <summary>
    /// The Yahoo Finance symbol of a priced benchmark; none for the inflation and the savings account.
    /// </summary>
    public static string? YahooOrDefault(Benchmark benchmark)
    {
        return benchmark switch
        {
            Benchmark.Sp500 => "SXR8.DE",
            Benchmark.MsciWorld => "IWDA.AS",
            Benchmark.MsciAcwi => "IUSQ.DE",
            Benchmark.Nasdaq100 => "SXRV.DE",
            Benchmark.Bitcoin => "BTC-EUR",
            Benchmark.CzechInflation or Benchmark.SavingsAccount => null,
            _ => throw new UnreachableException(),
        };
    }
}
