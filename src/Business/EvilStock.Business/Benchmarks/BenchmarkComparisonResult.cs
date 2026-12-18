using EvilBrains.EvilStock.Api.Contract.Benchmarks;
using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Benchmarks;

public readonly union BenchmarkComparisonResult(BenchmarkComparisonItem, InvestmentHistoryFailure);
