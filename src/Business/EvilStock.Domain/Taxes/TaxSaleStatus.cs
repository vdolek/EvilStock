namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxSaleStatus
{
    /// <summary>
    /// The income of the year's sales is within the limit.
    /// </summary>
    ExemptLimit,

    /// <summary>
    /// Every lot passed the holding test.
    /// </summary>
    ExemptTest,

    /// <summary>
    /// Some lots passed the holding test.
    /// </summary>
    PartlyExempt,

    Taxable,

    /// <summary>
    /// Taxable at a loss, offset against the gains of the year.
    /// </summary>
    LossOffset,
}
