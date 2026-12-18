using EvilBrains.EvilStock.Api.Contract.Accounts;

namespace EvilBrains.EvilStock.Business.Accounts;

public interface IAccountService
{
    /// <summary>
    /// By platform and name.
    /// </summary>
    public Task<IReadOnlyList<AccountItem>> ListAccounts(CancellationToken token);

    public Task<AccountCreateResult> CreateAccount(AccountCreate request, CancellationToken token);

    /// <summary>
    /// A Trading 212 account keeps its name.
    /// </summary>
    public Task<AccountRenameResult> RenameAccount(Guid accountId, AccountUpdate request, CancellationToken token);
}
