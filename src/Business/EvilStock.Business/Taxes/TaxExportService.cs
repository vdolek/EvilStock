using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

internal sealed class TaxExportService(ITaxReportService reports) : ITaxExportService
{
    public async Task<TaxExportResult> Export(int? year, TaxRateKind? rate, int? taxRate, TaxExportFormat format, CancellationToken token)
    {
        var result = await reports.GetTaxReport(year, rate, taxRate, token);

        if (result is not TaxReportItem report)
            return (TaxReportFailure)result.Value;

        var name = string.Create(CultureInfo.InvariantCulture, $"dane-{report.Year}");

        return format switch
        {
            TaxExportFormat.Csv => new TaxExportFile($"{name}.csv", "text/csv; charset=utf-8", TaxExportCsv.Write(report)),
            TaxExportFormat.Xlsx => new TaxExportFile($"{name}.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", TaxExportXlsx.Write(report)),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }
}
