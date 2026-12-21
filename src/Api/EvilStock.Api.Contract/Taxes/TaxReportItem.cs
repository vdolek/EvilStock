using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// The tax report of a year: the years it can be made for, newest first; the rate kind and the income tax rate it uses,
/// in percent; both rate kinds with their estimates; the sections, the rows of the return, the warnings and the outlook.
/// </summary>
public sealed record TaxReportItem
{
    public required IReadOnlyList<int> Years { get; init; }

    public required int Year { get; init; }

    /// <summary>
    /// The year is the current one, so its sales and rates may still change.
    /// </summary>
    public required bool YearOpen { get; init; }

    public required TaxRateKind Rate { get; init; }

    public required int TaxRate { get; init; }

    public required IReadOnlyList<TaxRateOption> RateOptions { get; init; }

    public required TaxSectionItem Securities { get; init; }

    public required TaxSectionItem Crypto { get; init; }

    public required TaxForeignItem Foreign { get; init; }

    public required TaxSharesItem Shares { get; init; }

    public required IReadOnlyList<TaxRewardItem> Rewards { get; init; }

    public required IReadOnlyList<TaxFilingItem> Filing { get; init; }

    public required IReadOnlyList<TaxWarningItem> Warnings { get; init; }

    /// <summary>
    /// The outlook of an open year; none for a closed one.
    /// </summary>
    public TaxOutlookItem? Outlook { get; init; }

    /// <summary>
    /// The taxes and the insurance of the report in CZK.
    /// </summary>
    public required decimal Estimate { get; init; }
}
