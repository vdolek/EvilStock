namespace EvilBrains.EvilStock.Domain.Prices.Cnb;

/// <summary>
/// CZK for one unit of the currency on the day the rate is valid for.
/// </summary>
public sealed record CnbRate(string CurrencyCode, DateOnly Day, decimal Rate);
