namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The report of a year at both rate kinds and the kind with the lower estimate, the daily one where the year has no
/// uniform rate.
/// </summary>
public sealed record TaxRateComparison(TaxReportSet Daily, TaxReportSet Uniform, TaxRateKind Better)
{
    /// <summary>
    /// The chosen kind; the better one without a choice or with a uniform rate the year lacks.
    /// </summary>
    public TaxRateKind Kind(TaxRateKind? chosen)
    {
        return chosen is { } kind && !(kind == TaxRateKind.Uniform && this.Uniform.Fallback) ? kind : this.Better;
    }
}
