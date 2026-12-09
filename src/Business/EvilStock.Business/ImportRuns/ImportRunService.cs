using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.ImportRuns;

internal sealed class ImportRunService(ApplicationDbContext dbContext) : IImportRunService
{
    private const int Count = 20;

    public async Task<IReadOnlyList<ImportRunItem>> ListImportRuns(CancellationToken token)
    {
        return await dbContext.ImportRuns
            .OrderByDescending(static run => run.Started)
            .ThenByDescending(static run => run.Id)
            .Take(Count)
            .Select(ImportRunItems.FromRun)
            .ToListAsync(token);
    }
}
