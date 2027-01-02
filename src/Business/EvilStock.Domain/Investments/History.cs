namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The days and the period of a selection; <c>AssetsWithoutPrice</c> lists what it held on a day of the range with no
/// price to value it, <c>UnpairedTransfers</c> lists its transfers taken as a deposit or a withdrawal for want of
/// their other side, and <c>Inflows</c> and <c>Outflows</c> what came into and left it within the range, in the order
/// booked. <c>HeldAtEnd</c> lists what it holds at the end of the last day and <c>WithoutPriceAtEnd</c> what of it has
/// no price then.
/// </summary>
public sealed record History(
    IReadOnlyList<HistoryDay> Days,
    HistoryPeriod Period,
    IReadOnlyList<Guid> AssetsWithoutPrice,
    IReadOnlyList<Guid> UnpairedTransfers,
    IReadOnlyList<HistoryInflow> Inflows,
    IReadOnlyList<HistoryOutflow> Outflows,
    IReadOnlyList<Guid> HeldAtEnd,
    IReadOnlyList<Guid> WithoutPriceAtEnd);
