namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxRewardKind
{
    /// <summary>
    /// Staking rewards: income from capital (§ 10 odst. 1 písm. r ZDP), kind F of the § 10 table.
    /// </summary>
    Staking,

    /// <summary>
    /// Rewards given for nothing in return, such as for a course: gratuitous income (§ 10 odst. 1 písm. n ZDP), kind G
    /// of the § 10 table.
    /// </summary>
    Gift,
}
