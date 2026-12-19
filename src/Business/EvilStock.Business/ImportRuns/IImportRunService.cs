using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Business.ImportRuns;

public interface IImportRunService
{
    /// <summary>
    /// A page of the uploads and downloads of the sources, of every source when none is given, newest first.
    /// </summary>
    public Task<ImportRunPageItem> ListImportRuns(ImportRunQuery query, CancellationToken token);

    /// <summary>
    /// What a delete of the run takes back, or why it cannot be deleted.
    /// </summary>
    public Task<ImportRunDeletionResult> PreviewImportRunDelete(Guid importRunId, CancellationToken token);

    /// <summary>
    /// Takes back the latest upload of an account that did not fail, or its latest download that added transactions:
    /// the run's transactions and the portfolios left without any. The run stays, marked deleted; assets and their
    /// prices stay. The next download brings a deleted download's transactions again.
    /// </summary>
    public Task<ImportRunDeleteOutcome> DeleteImportRun(Guid importRunId, CancellationToken token);
}
