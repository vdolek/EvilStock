using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Business.Projections;

public interface IProjectionService
{
    /// <summary>
    /// The projection of the selection, chosen as by the investment history, from today to <paramref name="to"/> with
    /// the <paramref name="deposits"/> and the mean return of the <paramref name="model"/>. Its history starts at <paramref name="from"/>, or at the selection's first
    /// transaction without it or when that is later.
    /// </summary>
    public Task<ProjectionResult> GetProjection(
        SelectionQuery selectionQuery,
        DateOnly? from,
        DateOnly to,
        DepositMode deposits,
        ProjectionModel model,
        CancellationToken token);
}
