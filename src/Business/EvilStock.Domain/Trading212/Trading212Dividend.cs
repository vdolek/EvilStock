namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// One payout of one instrument in the account's currency. <c>GrossAmountPerShare</c> is what one piece paid before the
/// tax withheld at source, in the instrument's currency.
/// </summary>
public sealed record Trading212Dividend(
    string Reference,
    decimal Amount,
    string Currency,
    DateTimeOffset PaidOn,
    string Type,
    Trading212Instrument Instrument,
    decimal? GrossAmountPerShare = null,
    decimal? Quantity = null)
{
    private const string Pence = "GBX";

    /// <summary>
    /// What the payout paid before the tax withheld at source, in pounds for an instrument quoted in pence; none where
    /// the source gives no amount per piece or no pieces.
    /// </summary>
    public PlannedGross? GrossOrDefault()
    {
        if (this is not { GrossAmountPerShare: { } perShare, Quantity: { } quantity })
            return null;

        return string.Equals(this.Instrument.Currency, Pence, StringComparison.Ordinal)
            ? new PlannedGross(perShare * quantity / 100, "GBP")
            : new PlannedGross(perShare * quantity, this.Instrument.Currency);
    }
}
