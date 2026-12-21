namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The tax report of a year at one rate kind and income tax rate; the estimate sums the taxes and the insurance. A
/// uniform report falls back where an amount's year has no uniform rate and takes the daily one.
/// </summary>
public sealed record TaxReportSet(
    int Year,
    TaxRateKind Rate,
    decimal TaxRate,
    TaxSection Securities,
    TaxSection Crypto,
    TaxForeignIncome Foreign,
    TaxShares Shares,
    TaxRewards Rewards,
    List<TaxFilingRow> Filing,
    List<TaxReportWarning> Warnings,
    decimal Estimate,
    bool Fallback);
