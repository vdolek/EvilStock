using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Business.Projections;

public interface IProjectionService
{
    /// <summary>
    /// The projection of the selection, chosen as by the investment history, from today to <paramref name="to"/> with
    /// the <paramref name="deposits"/>. Its history starts at <paramref name="from"/>, or at the selection's first
    /// transaction without it or when that is later.
    /// </summary>
    public Task<ProjectionResult> GetProjection(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        bool allTags,
        DateOnly? from,
        DateOnly to,
        DepositMode deposits,
        CancellationToken token);
}
