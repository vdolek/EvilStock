using System.Text;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace EvilBrains.EvilStock.Business.ImportRuns;

/// <summary>
/// Records the runs of the uploads and the downloads that bring transactions.
/// </summary>
internal sealed class ImportRunRecorder(ApplicationDbContext dbContext, PriceDownloadSignal priceDownloads, TimeProvider clock)
{
    /// <summary>
    /// Adds the run as failed; it holds once a <c>Finish</c> method updates it in the caller's transaction.
    /// </summary>
    public ImportRun Start(DataSource source, Guid? accountId, DateTime started)
    {
        var run = new ImportRun { Source = source, AccountId = accountId, Started = started, Finished = started, Outcome = ImportOutcome.Failed };

        dbContext.ImportRuns.Add(run);

        return run;
    }

    /// <summary>
    /// Ends the run with its rows and the whole warnings that fit; a warning makes it succeed with warnings.
    /// </summary>
    public async Task<ImportOutcome> Finish(ImportRun run, int newRows, IReadOnlyList<string> warnings, CancellationToken token)
    {
        var outcome = Outcome(warnings);

        await this.Update(run.Id, outcome, newRows, warnings, static _ => { }, token);

        return outcome;
    }

    /// <summary>
    /// Ends the run of an account that may have been created during the run.
    /// </summary>
    public async Task FinishForAccount(ImportRun run, Guid? accountId, int newRows, IReadOnlyList<string> warnings, CancellationToken token)
    {
        await this.Update(run.Id, Outcome(warnings), newRows, warnings, setters => setters.SetProperty(static importRun => importRun.AccountId, accountId), token);
    }

    /// <summary>
    /// Ends the run with its own outcome and error.
    /// </summary>
    public async Task FinishWith(ImportRun run, ImportOutcome outcome, int newRows, IReadOnlyList<string> warnings, string? error, CancellationToken token)
    {
        await this.Update(run.Id, outcome, newRows, warnings, setters => setters.SetProperty(static importRun => importRun.Error, error), token);
    }

    /// <summary>
    /// Wakes the price download; the run ends after the commit, so a download that listed its assets before is not
    /// taken for one that saw them. Runs whatever the request does, since the rows are committed.
    /// </summary>
    public async Task AnnounceNewRows(Guid importRunId)
    {
        await dbContext.ImportRuns
            .Where(run => run.Id == importRunId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Finished, clock.GetUtcNow().UtcDateTime), CancellationToken.None);

        priceDownloads.Request();
    }

    /// <summary>
    /// Records a run that stored nothing: a refused file or a failed download.
    /// </summary>
    public async Task Fail(DataSource source, Guid? accountId, DateTime started, string error, CancellationToken token)
    {
        dbContext.ChangeTracker.Clear();
        dbContext.ImportRuns.Add(new ImportRun
        {
            Source = source,
            AccountId = accountId,
            Started = started,
            Finished = clock.GetUtcNow().UtcDateTime,
            Outcome = ImportOutcome.Failed,
            Error = error,
        });

        await dbContext.SaveChangesAsync(token);
    }

    private static ImportOutcome Outcome(IReadOnlyList<string> warnings)
    {
        return warnings.Count == 0 ? ImportOutcome.Succeeded : ImportOutcome.SucceededWithWarnings;
    }

    private async Task Update(
        Guid importRunId,
        ImportOutcome outcome,
        int newRows,
        IReadOnlyList<string> warnings,
        Action<UpdateSettersBuilder<ImportRun>> setOwn,
        CancellationToken token)
    {
        var joined = new StringBuilder();

        // Whole warnings that fit.
        foreach (var warning in warnings.TakeWhile(warning => joined.Length + warning.Length + 1 <= ImportRun.WarningsMaxLength))
            joined.Append(warning).Append('\n');

        await dbContext.ImportRuns
            .Where(importRun => importRun.Id == importRunId)
            .ExecuteUpdateAsync(
                setters =>
                {
                    setOwn(setters);
                    setters
                        .SetProperty(static importRun => importRun.Finished, clock.GetUtcNow().UtcDateTime)
                        .SetProperty(static importRun => importRun.Outcome, outcome)
                        .SetProperty(static importRun => importRun.NewRows, newRows)
                        .SetProperty(static importRun => importRun.Warnings, warnings.Count == 0 ? null : joined.ToString().TrimEnd('\n'));
                },
                token);
    }
}
