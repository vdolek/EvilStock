using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.ImportRuns;

internal interface IImportRunRecorder
{
    /// <summary>
    /// Adds the run as failed; it holds once a <c>Finish</c> method updates it in the caller's transaction.
    /// </summary>
    public ImportRun Start(DataSource source, Guid? accountId, DateTime started);

    /// <summary>
    /// Ends the run with its rows and the whole warnings that fit; a warning makes it succeed with warnings.
    /// </summary>
    public Task<ImportOutcome> Finish(ImportRun run, int newRows, IReadOnlyList<string> warnings, CancellationToken token);

    /// <summary>
    /// Ends the run of an account that may have been created during the run.
    /// </summary>
    public Task FinishForAccount(ImportRun run, Guid? accountId, int newRows, IReadOnlyList<string> warnings, CancellationToken token);

    /// <summary>
    /// Ends the run with its own outcome and error.
    /// </summary>
    public Task FinishWith(ImportRun run, ImportOutcome outcome, int newRows, IReadOnlyList<string> warnings, string? error, int? httpStatus, CancellationToken token);

    /// <summary>
    /// Wakes the price download; the run ends after the commit, so a download that listed its assets before is not
    /// taken for one that saw them. Runs whatever the request does, since the rows are committed.
    /// </summary>
    public Task AnnounceNewRows(Guid importRunId);

    /// <summary>
    /// Records a run that stored nothing: a refused file or a failed download.
    /// </summary>
    public Task Fail(DataSource source, Guid? accountId, DateTime started, string error, int? httpStatus, CancellationToken token);
}
