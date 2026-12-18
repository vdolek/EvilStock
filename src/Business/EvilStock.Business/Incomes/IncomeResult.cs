using EvilBrains.EvilStock.Api.Contract.Incomes;
using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Incomes;

public readonly union IncomeResult(IncomeItem, InvestmentHistoryFailure);
