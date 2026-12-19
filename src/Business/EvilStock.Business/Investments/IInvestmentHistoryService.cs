namespace EvilBrains.EvilStock.Business.Investments;

public interface IInvestmentHistoryService
{
    /// <summary>
    /// The portfolios of the <paramref name="tagIds"/> and, when <paramref name="untagged"/>, those without a tag, each
    /// once, with a row a tag; else the <paramref name="portfolioIds"/>, every portfolio without any. From the
    /// selection's first transaction without <paramref name="from"/>, to today in Prague without <paramref name="to"/>.
    /// </summary>
    public Task<InvestmentHistoryResult> GetInvestmentHistory(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token);
}
