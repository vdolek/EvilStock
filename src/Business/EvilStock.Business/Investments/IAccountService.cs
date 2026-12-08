using EvilBrains.EvilStock.Api.Contract.Investments;

namespace EvilBrains.EvilStock.Business.Investments;

public interface IAccountService
{
    /// <summary>
    /// By platform and name.
    /// </summary>
    public Task<IReadOnlyList<AccountItem>> ListAccounts(CancellationToken token);

    public Task<AccountCreateResult> CreateAccount(AccountCreate request, CancellationToken token);
}
