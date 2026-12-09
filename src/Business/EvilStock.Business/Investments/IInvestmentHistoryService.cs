namespace EvilBrains.EvilStock.Business.Investments;

public interface IInvestmentHistoryService
{
    /// <summary>
    /// Every portfolio without any <paramref name="portfolioIds"/>, from the selection's first transaction without
    /// <paramref name="from"/>, to today in Prague without <paramref name="to"/>.
    /// </summary>
    public Task<InvestmentHistoryResult> GetInvestmentHistory(IReadOnlyList<Guid>? portfolioIds, DateOnly? from, DateOnly? to, CancellationToken token);
}
