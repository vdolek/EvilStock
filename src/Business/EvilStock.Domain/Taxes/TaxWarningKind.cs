namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxWarningKind
{
    /// <summary>
    /// Pieces came from outside the records unconfirmed; their cost is unknown.
    /// </summary>
    UnpairedInflow,

    /// <summary>
    /// Pieces left the records unconfirmed; a payment with them is a sale.
    /// </summary>
    UnpairedOutflow,

    /// <summary>
    /// A value of the day was needed and the asset has no price.
    /// </summary>
    MissingPrice,

    /// <summary>
    /// More pieces left than the lots of the account hold; the rest has an unknown cost.
    /// </summary>
    MissingLots,
}
