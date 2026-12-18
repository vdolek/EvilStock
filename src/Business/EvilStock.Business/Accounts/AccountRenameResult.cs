using EvilBrains.EvilStock.Api.Contract.Accounts;

namespace EvilBrains.EvilStock.Business.Accounts;

public readonly union AccountRenameResult(AccountItem, AccountFailure);
