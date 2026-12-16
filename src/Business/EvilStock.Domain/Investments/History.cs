namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The days and the period of a selection; <c>AssetsWithoutPrice</c> lists what it held on a day of the range with no
/// price to value it, <c>UnpairedTransfers</c> lists its transfers taken as a deposit or a withdrawal for want of
/// their other side, <c>TransferValues</c> the value of the day of each of its transfers, and <c>Inflows</c> and <c>Outflows</c>
/// what came into and left it within the range, in the order booked.
/// </summary>
public sealed record History(
    IReadOnlyList<HistoryDay> Days,
    HistoryPeriod Period,
    IReadOnlyList<Guid> AssetsWithoutPrice,
    IReadOnlyList<Guid> UnpairedTransfers,
    IReadOnlyDictionary<Guid, decimal?> TransferValues,
    IReadOnlyList<HistoryInflow> Inflows,
    IReadOnlyList<HistoryOutflow> Outflows);
