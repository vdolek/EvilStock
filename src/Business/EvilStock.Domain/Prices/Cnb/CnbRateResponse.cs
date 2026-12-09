namespace EvilBrains.EvilStock.Domain.Prices.Cnb;

/// <summary>
/// CZK for <c>Amount</c> units of the currency.
/// </summary>
public sealed record CnbRateResponse(string CurrencyCode, DateOnly ValidFor, decimal Amount, decimal Rate);
