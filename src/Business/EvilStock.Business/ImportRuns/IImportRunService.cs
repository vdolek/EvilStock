using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Business.ImportRuns;

public interface IImportRunService
{
    /// <summary>
    /// The latest uploads and downloads, newest first.
    /// </summary>
    public Task<IReadOnlyList<ImportRunItem>> ListImportRuns(CancellationToken token);
}
