namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The tax report of a year at one rate kind and income tax rate; the estimate sums the taxes and the insurance.
/// </summary>
public sealed record TaxReportSet(
    int Year,
    TaxRateKind Rate,
    decimal TaxRate,
    TaxSection Securities,
    TaxSection Crypto,
    TaxForeignIncome Foreign,
    TaxShares Shares,
    List<TaxFilingRow> Filing,
    List<TaxReportWarning> Warnings,
    decimal Estimate);
