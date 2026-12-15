namespace EvilBrains.EvilStock.Api.Contract.ImportRuns;

/// <summary>
/// One page of the runs, newest first.
/// </summary>
public sealed record ImportRunPageItem
{
    public required IReadOnlyList<ImportRunItem> Items { get; init; }

    /// <summary>
    /// The runs on all pages.
    /// </summary>
    public required int Total { get; init; }

    /// <summary>
    /// The successful downloads of the sources that added nothing, hidden or not.
    /// </summary>
    public required int Unchanged { get; init; }
}
