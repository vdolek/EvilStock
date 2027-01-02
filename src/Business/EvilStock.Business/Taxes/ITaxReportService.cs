using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

public interface ITaxReportService
{
    /// <summary>
    /// Remembers the rate kind of the year; only a year of the report takes one.
    /// </summary>
    public Task<TaxReportFailure?> ChooseRate(int year, TaxRateKind rate, CancellationToken token);

    /// <summary>
    /// The tax report of the year, the current one without it, at the rate kind, the year's chosen one without it, the
    /// better one without a choice or when the uniform rate is unavailable, and at the income tax rate of 15 or 23 percent, 23 without it.
    /// </summary>
    public Task<TaxReportResult> GetTaxReport(int? year, TaxRateKind? rate, int? taxRate, CancellationToken token);
}
