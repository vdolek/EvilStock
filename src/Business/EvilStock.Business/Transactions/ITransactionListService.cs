namespace EvilBrains.EvilStock.Business.Transactions;

public interface ITransactionListService
{
    /// <summary>
    /// The transactions of the selection over the range as the user reads them, filtered, one page.
    /// </summary>
    public Task<TransactionListResult> GetTransactions(TransactionListQuery query, CancellationToken token);
}
