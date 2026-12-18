using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

public interface ITaxReportService
{
    /// <summary>
    /// The tax report of the year, the current one without it, at the rate kind, the better one without it or when the
    /// uniform rate is unavailable, and at the income tax rate of 15 or 23 percent, 23 without it.
    /// </summary>
    public Task<TaxReportResult> GetTaxReport(int? year, TaxRateKind? rate, int? taxRate, CancellationToken token);
}
