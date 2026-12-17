namespace EvilBrains.EvilStock.Domain.Investments;

public enum ImportOutcome
{
    Succeeded,

    /// <summary>
    /// Done, except for what the warnings name.
    /// </summary>
    SucceededWithWarnings,

    Failed,
}
