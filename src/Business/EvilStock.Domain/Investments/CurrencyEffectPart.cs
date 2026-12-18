namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The profit of one currency part over a range: the assets it holds at the end and the value of its cash, its CZK rate
/// at the end of the day before the range and at its end, and the profit split into price, income and fees, and rate.
/// The koruna and crypto have no rate and no rate effect.
/// </summary>
public sealed record CurrencyEffectPart(
    string Key,
    int AssetCount,
    decimal Cash,
    decimal? RateFrom,
    decimal? RateTo,
    decimal Profit,
    decimal Price,
    decimal Income,
    decimal? Fx,
    IReadOnlyList<decimal>? FxDays);
