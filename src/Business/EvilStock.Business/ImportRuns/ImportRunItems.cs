using System.Linq.Expressions;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Data.Entities;

namespace EvilBrains.EvilStock.Business.ImportRuns;

internal static class ImportRunItems
{
    public static readonly Expression<Func<ImportRun, ImportRunItem>> FromRun = static run => new ImportRunItem
    {
        Id = run.Id,
        Source = run.Source,
        AccountId = run.AccountId,
        AccountName = run.Account == null ? null : run.Account.Name,
        Started = run.Started,
        Finished = run.Finished,
        Outcome = run.Outcome,
        NewRows = run.NewRows,
        Error = run.Error,
        HttpStatus = run.HttpStatus,
        Warnings = run.Warnings == null ? Array.Empty<string>() : run.Warnings.Split('\n', StringSplitOptions.None),
        Deleted = run.Deleted,
        Deletable = false,
    };
}
