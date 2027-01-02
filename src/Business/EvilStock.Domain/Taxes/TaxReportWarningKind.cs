namespace EvilBrains.EvilStock.Domain.Taxes;

public enum TaxReportWarningKind
{
    UnpairedInflow,

    UnpairedOutflow,

    MissingPrice,

    MissingLots,

    /// <summary>
    /// A currency has no rate for an event.
    /// </summary>
    MissingRate,

    /// <summary>
    /// A dividend without its gross amount; nothing withheld is counted.
    /// </summary>
    MissingGross,

    /// <summary>
    /// A dividend from an asset without an ISIN or with an international one; its source country is unknown and it
    /// counts as foreign.
    /// </summary>
    UnknownCountry,

    /// <summary>
    /// A dividend withheld above the treaty rate of its country; the return credits that rate, the rest is claimed abroad.
    /// </summary>
    ExcessWithholding,

    /// <summary>
    /// A dividend or interest paid in pieces, not in cash; it is not in the report.
    /// </summary>
    IncomeWithoutCash,

    /// <summary>
    /// The uniform rate of the year is provisional.
    /// </summary>
    ProvisionalRate,

    /// <summary>
    /// A coin looks like a stablecoin and is not on the list of e-money tokens.
    /// </summary>
    UnknownStablecoin,

    /// <summary>
    /// An account granted shares in a year without its taxation set.
    /// </summary>
    MissingShareRate,

    /// <summary>
    /// An exempt sale whose income exceeds the limit of the notice.
    /// </summary>
    ExemptNotice,

    /// <summary>
    /// The rows are those of the last known form.
    /// </summary>
    UnknownForm,

    /// <summary>
    /// A taxable sale of employee shares whose allocation year has no chosen rate kind.
    /// </summary>
    UnchosenGrantRate,

    /// <summary>
    /// Tax withheld in a country whose treaty rate is not verified; the credit takes 15 %.
    /// </summary>
    UnverifiedTreatyRate,

    /// <summary>
    /// An e-money token exempted by the holding test; the Financial Administration has not commented on it.
    /// </summary>
    ExemptStablecoin,
}
