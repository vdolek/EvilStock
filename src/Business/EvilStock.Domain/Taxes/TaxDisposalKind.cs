namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxDisposalKind
{
    /// <summary>
    /// Sold for cash.
    /// </summary>
    Sale,

    /// <summary>
    /// Exchanged for another asset.
    /// </summary>
    Exchange,

    /// <summary>
    /// Left the records without anything received: a withdrawal, a transfer out without its other side, a fee paid in
    /// pieces.
    /// </summary>
    Outflow,
}
