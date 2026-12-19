namespace EvilBrains.EvilStock.Business.Allocations;

public interface IAllocationService
{
    /// <summary>
    /// The value of the selection, chosen as by the investment history, split by <paramref name="by"/>, day by day from
    /// the selection's first transaction without <paramref name="from"/>, to today in Prague without
    /// <paramref name="to"/>.
    /// </summary>
    public Task<AllocationResult> GetAllocation(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly? to,
        AllocationDimension by,
        CancellationToken token);
}
