using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Business.ImportRuns;

public interface IImportRunService
{
    /// <summary>
    /// The latest uploads and downloads, newest first.
    /// </summary>
    public Task<IReadOnlyList<ImportRunItem>> ListImportRuns(CancellationToken token);

    /// <summary>
    /// Takes back the latest successful upload of an account: its transactions and the portfolios left without any. The
    /// run stays, marked deleted; assets and their prices stay.
    /// </summary>
    public Task<ImportRunDeleteOutcome> DeleteImportRun(Guid id, CancellationToken token);
}
