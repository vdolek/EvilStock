using System.Text;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;

namespace EvilBrains.EvilStock.Business.ImportRuns;

/// <summary>
/// Records the runs of the uploads and the downloads that bring transactions.
/// </summary>
internal sealed class ImportRunRecorder(ApplicationDbContext dbContext, IUserContext userContext, IPriceDownloadSignal priceDownloads, TimeProvider clock) : IImportRunRecorder
{
    public ImportRun Start(DataSource source, Guid? accountId, DateTime started)
    {
        var run = new ImportRun { UserId = userContext.UserId, Source = source, AccountId = accountId, Started = started, Finished = started, Outcome = ImportOutcome.Failed };

        dbContext.ImportRuns.Add(run);

        return run;
    }

    public async Task<ImportOutcome> Finish(ImportRun run, int newRows, IReadOnlyList<string> warnings, CancellationToken token)
    {
        var outcome = Outcome(warnings);

        await this.Update(run.Id, outcome, newRows, warnings, static _ => { }, token);

        return outcome;
    }

    public async Task FinishForAccount(ImportRun run, Guid? accountId, int newRows, IReadOnlyList<string> warnings, CancellationToken token)
    {
        await this.Update(run.Id, Outcome(warnings), newRows, warnings, setters => setters.SetProperty(static importRun => importRun.AccountId, accountId), token);
    }

    public async Task FinishWith(ImportRun run, ImportOutcome outcome, int newRows, IReadOnlyList<string> warnings, string? error, int? httpStatus, CancellationToken token)
    {
        await this.Update(
            run.Id,
            outcome,
            newRows,
            warnings,
            setters => setters.SetProperty(static importRun => importRun.Error, error).SetProperty(static importRun => importRun.HttpStatus, httpStatus),
            token);
    }

    public async Task AnnounceNewRows(Guid importRunId)
    {
        await dbContext.ImportRuns
            .Where(run => run.Id == importRunId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Finished, clock.GetUtcNow().UtcDateTime), CancellationToken.None);

        priceDownloads.Request(userId: null);
    }

    public async Task Fail(DataSource source, Guid? accountId, DateTime started, string error, int? httpStatus, CancellationToken token)
    {
        dbContext.ChangeTracker.Clear();
        dbContext.ImportRuns.Add(new ImportRun
        {
            UserId = userContext.UserId,
            Source = source,
            AccountId = accountId,
            Started = started,
            Finished = clock.GetUtcNow().UtcDateTime,
            Outcome = ImportOutcome.Failed,
            Error = error,
            HttpStatus = httpStatus,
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
