namespace EvilBrains.EvilStock.Business.Incomes;

public interface IIncomeService
{
    /// <summary>
    /// The income of the selection, chosen as by the investment history, from the selection's first transaction without
    /// <paramref name="from"/>, to today in Prague without <paramref name="to"/>.
    /// </summary>
    public Task<IncomeResult> GetIncome(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token);
}
