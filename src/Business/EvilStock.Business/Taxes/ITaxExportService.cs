using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

public interface ITaxExportService
{
    /// <summary>
    /// The tax report of <see cref="ITaxReportService.GetTaxReport"/> as a file of the format.
    /// </summary>
    public Task<TaxExportResult> Export(int? year, TaxRateKind? rate, int? taxRate, TaxExportFormat format, CancellationToken token);
}
