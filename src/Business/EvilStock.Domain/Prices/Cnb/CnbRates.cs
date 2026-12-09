namespace EvilBrains.EvilStock.Domain.Prices.Cnb;

public static class CnbRates
{
    /// <summary>
    /// The rate of one unit of each currency; throws a <see cref="FormatException"/> on a rate that is no rate.
    /// </summary>
    public static IReadOnlyList<CnbRate> Read(CnbRatesResponse response)
    {
        return [.. response.Rates.Select(Rate)];
    }

    private static CnbRate Rate(CnbRateResponse rate)
    {
        if (rate.CurrencyCode is not { Length: > 0 and <= 8 } || rate.Amount <= 0 || rate.Rate <= 0)
            throw new FormatException("A rate has no currency code, or no positive amount or rate.");

        return new CnbRate(rate.CurrencyCode, rate.ValidFor, rate.Rate / rate.Amount);
    }
}
