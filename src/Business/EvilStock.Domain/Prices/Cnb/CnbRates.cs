namespace EvilBrains.EvilStock.Domain.Prices.Cnb;

public static class CnbRates
{
    /// <summary>
    /// The rate of one unit of each currency; throws a <see cref="FormatException"/> on a rate that is no rate.
    /// </summary>
    public static IReadOnlyList<CnbRate> Read(CnbRatesResponse response)
    {
        return response.Rates.Select(Rate).ToArray();
    }

    /// <summary>
    /// Whether a rate of a currency downloaded from <paramref name="from"/> is stored while the years
    /// <paramref name="failedYears"/> failed: never one that leaves a day of a failed year missing between the stored
    /// rates.
    /// </summary>
    public static bool IsStored(DateOnly day, IReadOnlyList<int> failedYears, DateOnly from, StoredPriceRange? stored)
    {
        foreach (var year in failedYears)
        {
            if (year < from.Year)
                continue;

            // The year lacks days after the stored ones.
            if ((stored is null || stored.Last < new DateOnly(year, 12, 31)) && day.Year >= year)
                return false;

            // The year lacks days before the stored ones.
            if (stored is not null && stored.First > new DateOnly(year, 1, 1) && day < stored.First)
                return false;
        }

        return true;
    }

    private static CnbRate Rate(CnbRateResponse rate)
    {
        if (rate.CurrencyCode is not { Length: > 0 and <= 8 } || rate.Amount <= 0 || rate.Rate <= 0)
            throw new FormatException("A rate has no currency code, or no positive amount or rate.");

        return new CnbRate(rate.CurrencyCode, rate.ValidFor, rate.Rate / rate.Amount);
    }
}
