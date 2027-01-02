using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Shares;

/// <summary>
/// The splits a booking added to a portfolio, and the days of the splits it left out.
/// </summary>
internal sealed record SplitBooking(IReadOnlyList<StockSplit> Added, IReadOnlyList<DateOnly> LeftOut);
