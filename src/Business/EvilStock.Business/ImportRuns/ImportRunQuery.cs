using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.ImportRuns;

/// <summary>
/// Which runs to list: the sources, all when empty; without the successful downloads that added nothing when
/// <paramref name="HideUnchanged"/>; the 1-based page of <paramref name="PageSize"/> runs.
/// </summary>
public sealed record ImportRunQuery(IReadOnlyCollection<DataSource> Sources, bool HideUnchanged, int Page, int PageSize);
