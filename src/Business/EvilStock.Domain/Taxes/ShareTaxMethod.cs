namespace EvilBrains.EvilStock.Domain.Taxes;

public enum ShareTaxMethod
{
    /// <summary>
    /// Income of a self-employed person (OSVČ).
    /// </summary>
    Business,

    /// <summary>
    /// Income from employment.
    /// </summary>
    Employment,

    /// <summary>
    /// One rate the user sets.
    /// </summary>
    Custom,
}
