using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.ImportRuns;

/// <summary>
/// One upload or download.
/// </summary>
public sealed record ImportRunItem
{
    public required Guid Id { get; init; }

    public required DataSource Source { get; init; }

    /// <summary>
    /// The account the run brought transactions into; a price download has none.
    /// </summary>
    public Guid? AccountId { get; init; }

    public string? AccountName { get; init; }

    public required DateTime Started { get; init; }

    public required DateTime Finished { get; init; }

    public required ImportOutcome Outcome { get; init; }

    public required int NewRows { get; init; }

    /// <summary>
    /// What stopped the run.
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// The HTTP status a source answered a failed run with.
    /// </summary>
    public int? HttpStatus { get; init; }

    public required IReadOnlyList<string> Warnings { get; init; }

    /// <summary>
    /// When the user took the run back.
    /// </summary>
    public DateTime? Deleted { get; init; }

    /// <summary>
    /// The latest upload or download of its account and source that a delete takes back.
    /// </summary>
    public required bool Deletable { get; init; }
}
