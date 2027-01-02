namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A warning of the report with what it concerns, where it concerns one transaction, account or asset.
/// </summary>
public sealed record TaxReportWarning(TaxReportWarningKind Kind, Guid? TransactionId = null, DateOnly? Day = null, Guid? AccountId = null, Guid? AssetId = null, int? Year = null)
{
    /// <summary>
    /// The source country of a dividend a treaty warning concerns.
    /// </summary>
    public string? Country { get; init; }

    /// <summary>
    /// The verified treaty rate of the country in percent.
    /// </summary>
    public decimal? TreatyRate { get; init; }
}
