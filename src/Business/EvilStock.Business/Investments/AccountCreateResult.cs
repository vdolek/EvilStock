using EvilBrains.EvilStock.Api.Contract.Investments;

namespace EvilBrains.EvilStock.Business.Investments;

public readonly union AccountCreateResult(AccountItem, AccountCreateFailure);
