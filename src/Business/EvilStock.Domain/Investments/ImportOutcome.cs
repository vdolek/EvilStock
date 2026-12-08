namespace EvilBrains.EvilStock.Domain.Investments;

public enum ImportOutcome
{
    Succeeded = 1,

    /// <summary>
    /// Done, except for what the warnings name.
    /// </summary>
    SucceededWithWarnings = 2,

    Failed = 3,
}
