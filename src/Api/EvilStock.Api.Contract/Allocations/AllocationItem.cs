namespace EvilBrains.EvilStock.Api.Contract.Allocations;

/// <summary>
/// The value of the selection split into parts, in CZK, day by day from <c>From</c> to <c>To</c>.
/// </summary>
public sealed record AllocationItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    /// <summary>
    /// The day of the selection's first transaction; none without one.
    /// </summary>
    public DateOnly? FirstDay { get; init; }

    /// <summary>
    /// The value of the selection on the last day.
    /// </summary>
    public required decimal Total { get; init; }

    /// <summary>
    /// Every part with a value on any day of the range, by its value on the last day from the highest.
    /// </summary>
    public required IReadOnlyList<AllocationPartItem> Parts { get; init; }

    public required IReadOnlyList<DateOnly> Days { get; init; }

    /// <summary>
    /// The value of the selection on each of the days.
    /// </summary>
    public required IReadOnlyList<decimal> Totals { get; init; }

    /// <summary>
    /// The sum of the parts without values of their own on each of the days; none where every part has them or the
    /// parts overlap.
    /// </summary>
    public IReadOnlyList<decimal>? Other { get; init; }

    /// <summary>
    /// The symbols of what the selection held on a day of the range with no price to value it.
    /// </summary>
    public required IReadOnlyList<string> AssetsWithoutPrice { get; init; }

    /// <summary>
    /// The profit by currency part; only of the split by currency.
    /// </summary>
    public CurrencyEffectItem? CurrencyEffect { get; init; }
}
