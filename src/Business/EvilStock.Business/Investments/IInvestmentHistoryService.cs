namespace EvilBrains.EvilStock.Business.Investments;

public interface IInvestmentHistoryService
{
    /// <summary>
    /// The portfolios of the <paramref name="selectionQuery"/>, each once, with a row a tag when it selects tags. From the
    /// selection's first transaction without <paramref name="from"/>, to today in Prague without <paramref name="to"/>.
    /// </summary>
    public Task<InvestmentHistoryResult> GetInvestmentHistory(
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token);
}
