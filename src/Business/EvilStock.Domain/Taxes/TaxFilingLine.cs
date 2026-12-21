namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxFilingLine
{
    /// <summary>
    /// Příloha 1: income from employee share grants added to § 7.
    /// </summary>
    SharesIncome,

    /// <summary>
    /// Příloha 2, table of § 10: the sales of securities.
    /// </summary>
    SecuritiesIncome,

    SecuritiesExpenses,

    SecuritiesDifference,

    /// <summary>
    /// Příloha 2, table of § 10: the transfers of crypto-assets.
    /// </summary>
    CryptoIncome,

    CryptoExpenses,

    CryptoDifference,

    /// <summary>
    /// Příloha 2, table of § 10: staking rewards.
    /// </summary>
    StakingIncome,

    StakingExpenses,

    StakingDifference,

    /// <summary>
    /// Příloha 2, table of § 10: gratuitous rewards.
    /// </summary>
    GiftIncome,

    GiftExpenses,

    GiftDifference,

    OtherIncome,

    OtherExpenses,

    OtherBase,

    /// <summary>
    /// Příloha 4: dividends and interest from abroad.
    /// </summary>
    ForeignIncome,

    ForeignBase,

    SeparateBase,

    SeparateTax,

    CreditIncome,

    TaxPaidAbroad,

    Credit,

    TaxAfterCredit,
}
