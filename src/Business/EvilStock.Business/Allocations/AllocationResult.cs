using EvilBrains.EvilStock.Api.Contract.Allocations;
using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Allocations;

public readonly union AllocationResult(AllocationItem, InvestmentHistoryFailure);
