using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// The tax withheld from the account's dividends and not paid back yet, in CZK at the rates of each payout's day.
/// </summary>
internal sealed class Trading212WithheldTax(IEnumerable<Trading212Payout> payouts, Func<string, DateOnly, decimal?> czkRate)
{
    // A full refund may exceed the tax by the exchange rate: the rate moved, or the source converted at its own.
    private const decimal Tolerance = 1.1m;

    private readonly List<Trading212Payout> payouts = payouts.ToList();

    /// <summary>
    /// Whether the tax withheld up to the day covers a correction of <paramref name="amount"/> within the tolerance;
    /// none where the tax is unknown, for a missing rate or gross amount.
    /// </summary>
    public bool? Covers(decimal amount, string currency, DateOnly day)
    {
        if (czkRate(currency, day) is not { } rate)
            return null;

        var withheld = 0m;

        // The dividends of a day come before its corrections.
        foreach (var payout in this.payouts.Where(payout => payout.Day <= day).OrderBy(static payout => payout.Day).ThenBy(IsCorrection))
        {
            if (this.Tax(payout) is not { } tax)
                return null;

            if (!IsCorrection(payout))
                withheld += tax;

            // A correction above the tax is a deposit recorded before the limit held; it takes nothing back.
            else if (-tax <= withheld * Tolerance)
                withheld = Math.Max(withheld + tax, 0);
        }

        return amount * rate <= withheld * Tolerance;
    }

    public void Add(Trading212Payout payout)
    {
        this.payouts.Add(payout);
    }

    private static bool IsCorrection(Trading212Payout payout)
    {
        return payout is { Gross: 0, Net: > 0 };
    }

    private decimal? Tax(Trading212Payout payout)
    {
        if (payout is not { Gross: { } gross, GrossCurrency: { } grossCurrency })
            return null;

        if (czkRate(payout.Currency, payout.Day) is not { } netRate || czkRate(grossCurrency, payout.Day) is not { } grossRate)
            return null;

        if (gross == 0)
            return -payout.Net * netRate;

        return string.Equals(grossCurrency, payout.Currency, StringComparison.Ordinal)
            ? Math.Max(gross - payout.Net, 0) * netRate
            : Withholding.Tax(gross, Guid.Empty, grossRate, cash: null, payout.Net * netRate);
    }
}
