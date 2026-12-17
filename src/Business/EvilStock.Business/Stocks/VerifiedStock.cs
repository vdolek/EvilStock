using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Business.Stocks;

/// <summary>
/// A stock that passed the verification, its chart and its last close.
/// </summary>
internal sealed record VerifiedStock(string Symbol, PriceChart Chart, DayClose Close);
