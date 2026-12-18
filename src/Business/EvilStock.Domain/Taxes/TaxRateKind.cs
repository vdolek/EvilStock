namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxRateKind
{
    /// <summary>
    /// The ČNB rate of the day of each event.
    /// </summary>
    Daily,

    /// <summary>
    /// The uniform rate of the year of each event.
    /// </summary>
    Uniform,
}
