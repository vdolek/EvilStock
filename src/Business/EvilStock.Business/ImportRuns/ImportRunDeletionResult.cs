using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Business.ImportRuns;

public readonly union ImportRunDeletionResult(ImportRunDeletionItem, ImportRunDeleteOutcome);
