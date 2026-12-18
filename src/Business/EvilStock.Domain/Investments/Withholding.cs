namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The tax withheld at source from a dividend, derived from its gross amount and the cash it paid.
/// </summary>
public static class Withholding
{
    private const decimal ExchangeTolerance = 0.01m;

    /// <summary>
    /// The gross amount less the cash in CZK. Where the gross is in another currency than the cash, a difference within
    /// the tolerance or below zero is the exchange and the tax is zero. <paramref name="cash"/> is the cash entry,
    /// <paramref name="net"/> its value in CZK.
    /// </summary>
    public static decimal Tax(decimal gross, Guid grossCurrencyId, decimal grossRate, HistoryEntry? cash, decimal net)
    {
        if (cash is not null && cash.AssetId == grossCurrencyId)
            return (gross - cash.Quantity) * grossRate;

        var grossCzk = gross * grossRate;
        var tax = grossCzk - net;

        return tax > grossCzk * ExchangeTolerance ? tax : 0;
    }
}
