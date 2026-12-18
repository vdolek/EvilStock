namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value of a selection split into parts, day by day from <c>From</c> to <c>To</c>; <c>FirstDay</c> is the day of the
/// selection's first transaction, none without one. <c>Totals</c> is the value of
/// the selection on each day, <c>Other</c> the sum of the parts without days of their own, missing where no such part
/// is or the parts overlap. <c>AssetsWithoutPrice</c> lists what was held on a day of the range with no price.
/// </summary>
public sealed record AllocationSet(
    DateOnly From,
    DateOnly To,
    DateOnly? FirstDay,
    IReadOnlyList<DateOnly> Days,
    IReadOnlyList<decimal> Totals,
    IReadOnlyList<AllocationPart> Parts,
    IReadOnlyList<decimal>? Other,
    IReadOnlyList<Guid> AssetsWithoutPrice);
