using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A warning of the report with the transaction, the day, the account and the asset it concerns, where it concerns one.
/// </summary>
public sealed record TaxWarningItem
{
    public required TaxReportWarningKind Kind { get; init; }

    public Guid? TransactionId { get; init; }

    public DateOnly? Day { get; init; }

    public Guid? AccountId { get; init; }

    public string? AccountName { get; init; }

    public string? Symbol { get; init; }

    /// <summary>
    /// The allocation year an unchosen grant rate concerns.
    /// </summary>
    public int? Year { get; init; }

    /// <summary>
    /// The ISO code of the source country a treaty warning concerns.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>
    /// The treaty rate of the country in percent, where it is verified.
    /// </summary>
    public decimal? TreatyRate { get; init; }
}
