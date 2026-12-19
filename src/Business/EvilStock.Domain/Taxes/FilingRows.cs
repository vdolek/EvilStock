using System.Diagnostics;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Where each line goes in the forms of the return (25 5405, its attachments 1, 2 and 4) by the year they are for.
/// </summary>
public static class FilingRows
{
    // The years whose forms the rows were checked against.
    private static readonly int[] KnownYears = [2025, 2026];

    /// <summary>
    /// Whether the rows of the year's forms are known; an unknown year takes the rows of the last known one.
    /// </summary>
    public static bool Known(int year)
    {
        return KnownYears.Contains(year);
    }

    /// <summary>
    /// The row for the line, in whole korunas.
    /// </summary>
    public static TaxFilingRow Row(TaxFilingLine line, decimal value)
    {
        var (attachment, row) = line switch
        {
            TaxFilingLine.SharesIncome => (1, "101"),
            TaxFilingLine.SecuritiesIncome or TaxFilingLine.SecuritiesExpenses or TaxFilingLine.SecuritiesDifference => (2, "D"),
            TaxFilingLine.CryptoIncome or TaxFilingLine.CryptoExpenses or TaxFilingLine.CryptoDifference => (2, "C"),
            TaxFilingLine.StakingIncome or TaxFilingLine.StakingExpenses or TaxFilingLine.StakingDifference => (2, "F"),
            TaxFilingLine.GiftIncome or TaxFilingLine.GiftExpenses or TaxFilingLine.GiftDifference => (2, "G"),
            TaxFilingLine.OtherIncome => (2, "207"),
            TaxFilingLine.OtherExpenses => (2, "208"),
            TaxFilingLine.OtherBase => (2, "209"),
            TaxFilingLine.ForeignIncome => (4, "401a"),
            TaxFilingLine.ForeignBase => (4, "406"),
            TaxFilingLine.SeparateBase => (4, "409"),
            TaxFilingLine.SeparateTax => (4, "410"),
            TaxFilingLine.CreditIncome => (4, "411"),
            TaxFilingLine.TaxPaidAbroad => (4, "412"),
            TaxFilingLine.Credit => (4, "413"),
            TaxFilingLine.TaxAfterCredit => (4, "414"),
            _ => throw new UnreachableException(),
        };

        return new TaxFilingRow(line, attachment, row, Math.Round(value, 0, MidpointRounding.AwayFromZero), Code: null);
    }
}
