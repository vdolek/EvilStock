namespace EvilBrains.EvilStock.Business.Trading212;

internal sealed record Trading212Saved(Guid ImportRunId, int NewRows, int WarningCount);
