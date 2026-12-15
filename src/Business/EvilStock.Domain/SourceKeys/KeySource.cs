namespace EvilBrains.EvilStock.Domain.SourceKeys;

/// <summary>
/// A service the application reads with a key the user sets.
/// </summary>
public enum KeySource
{
    Trading212 = 1,

    /// <summary>
    /// The node BNB Smart Chain is read from.
    /// </summary>
    NodeReal = 2,
}
