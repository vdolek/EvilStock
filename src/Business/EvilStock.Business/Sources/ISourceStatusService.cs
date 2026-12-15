using EvilBrains.EvilStock.Api.Contract.Sources;

namespace EvilBrains.EvilStock.Business.Sources;

public interface ISourceStatusService
{
    /// <summary>
    /// The state of every source of data, in the order of the Import pages.
    /// </summary>
    public Task<IReadOnlyList<SourceStatusItem>> ListSourceStatuses(CancellationToken token);
}
