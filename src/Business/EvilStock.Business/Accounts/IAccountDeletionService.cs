namespace EvilBrains.EvilStock.Business.Accounts;

public interface IAccountDeletionService
{
    public Task<AccountDeletionResult> PreviewAccountDelete(Guid accountId, CancellationToken token);

    /// <summary>
    /// Deletes the account with its portfolios, transactions, runs, addresses and share taxation; pairs the rest again.
    /// </summary>
    public Task<AccountFailure?> DeleteAccount(Guid accountId, CancellationToken token);
}
