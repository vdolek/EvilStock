using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Business.Stocks;

namespace EvilBrains.EvilStock.Business.Accounts;

public readonly union AccountCreateResult(AccountItem, AccountCreateFailure, StockRejection);
