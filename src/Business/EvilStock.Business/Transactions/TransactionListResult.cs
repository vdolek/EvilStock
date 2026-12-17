using EvilBrains.EvilStock.Api.Contract.Transactions;
using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Transactions;

public readonly union TransactionListResult(TransactionListItem, InvestmentHistoryFailure);
