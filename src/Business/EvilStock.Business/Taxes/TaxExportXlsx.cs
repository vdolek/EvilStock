using ClosedXML.Excel;
using EvilBrains.EvilStock.Api.Contract.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// A tax report as a workbook: the summary, the rows of the return, the sales, their lots and the foreign income.
/// </summary>
internal static class TaxExportXlsx
{
    private const string Money = "#,##0.00 \"Kč\"";

    private const string Quantity = "#,##0.##########";

    private const string Day = "d. m. yyyy";

    private static readonly string[] SaleColumns =
    [
        "Druh", "Den", "Typ", "Symbol", "Název", "Účet", "Kusy", "Příjem", "Nabývací cena", "Poplatky", "Výsledek",
        "Osvobozený příjem", "Zdanitelný příjem", "Výdaje", "Držení od (dní)", "Držení do (dní)", "Daňově",
    ];

    public static byte[] Write(TaxReportItem report)
    {
        using var workbook = new XLWorkbook();

        Summary(workbook.AddWorksheet("Souhrn"), report);
        Filing(workbook.AddWorksheet("Do přiznání"), report);
        Sales(workbook.AddWorksheet("Prodeje"), report);
        Lots(workbook.AddWorksheet("Dávky"), report);
        Foreign(workbook.AddWorksheet("Zahraniční příjmy"), report);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);

        return stream.ToArray();
    }

    private static void Summary(IXLWorksheet sheet, TaxReportItem report)
    {
        var row = 1;

        void Line(string label, XLCellValue value, string? format = null)
        {
            sheet.Cell(row, 1).Value = label;
            sheet.Cell(row, 2).Value = value;

            if (format is not null)
                sheet.Cell(row, 2).Style.NumberFormat.Format = format;

            row++;
        }

        Line("Rok", report.Year);
        Line("Kurz", TaxExportTexts.Rate(report.Rate));
        Line("Sazba daně", string.Create(CultureInfo.InvariantCulture, $"{report.TaxRate} %"));
        Line("Odhad daně a pojistného", report.Estimate, Money);
        row++;

        foreach (var section in new[] { report.Securities, report.Crypto })
        {
            sheet.Cell(row++, 1).Value = TaxExportTexts.Category(section.Category);
            Line("Příjmy celkem", section.Income, Money);
            Line("Příjmy do limitu", section.LimitIncome, Money);

            if (section.Limit is { } limit)
                Line("Limit", limit, Money);

            Line("Osvobozeno", section.Exempt, Money);
            Line("Zdanitelné příjmy", section.TaxableIncome, Money);
            Line("Výdaje", section.Expenses, Money);
            Line("Základ", section.Base, Money);
            Line("Daň", section.Tax, Money);
            row++;
        }

        foreach (var reward in report.Rewards)
        {
            sheet.Cell(row++, 1).Value = TaxExportTexts.Reward(reward.Kind);
            Line("Připsáno", reward.Income, Money);
            Line("Zdanitelné příjmy", reward.TaxableIncome, Money);
            Line("Daň", reward.Tax, Money);
            row++;
        }

        sheet.Cell(row++, 1).Value = "Dividendy a úroky ze zahraničí";
        Line("Hrubé příjmy", report.Foreign.Gross, Money);
        Line("Sražená daň", report.Foreign.Withheld, Money);
        Line("Započtená daň", report.Foreign.Credit, Money);
        Line("Daň", report.Foreign.Tax, Money);
        Line("Doplatit", report.Foreign.ToPay, Money);
        row++;

        sheet.Cell(row++, 1).Value = "Zaměstnanecké akcie";
        Line("Příjem z přidělení", report.Shares.Income, Money);
        Line("Daň a pojistné", report.Shares.Tax, Money);

        sheet.Columns().AdjustToContents();
    }

    private static void Filing(IXLWorksheet sheet, TaxReportItem report)
    {
        Head(sheet, "Kde", "Co", "Hodnota");

        var row = 2;

        foreach (var line in report.Filing)
        {
            sheet.Cell(row, 1).Value = TaxExportTexts.Place(line);
            sheet.Cell(row, 2).Value = TaxExportTexts.Line(line.Line);
            sheet.Cell(row, 3).Value = line.Value;
            sheet.Cell(row, 3).Style.NumberFormat.Format = Money;
            row++;
        }

        sheet.Columns().AdjustToContents();
    }

    private static void Sales(IXLWorksheet sheet, TaxReportItem report)
    {
        Head(sheet, SaleColumns);

        var row = 2;

        foreach (var section in new[] { report.Securities, report.Crypto })
        {
            foreach (var sale in section.Sales)
            {
                sheet.Cell(row, 1).Value = TaxExportTexts.Category(section.Category);
                Date(sheet.Cell(row, 2), sale.Day);
                sheet.Cell(row, 3).Value = TaxExportTexts.Kind(sale.Kind);
                sheet.Cell(row, 4).Value = sale.Symbol;
                sheet.Cell(row, 5).Value = sale.Name ?? "";
                sheet.Cell(row, 6).Value = sale.AccountName;
                Number(sheet.Cell(row, 7), sale.Quantity, Quantity);
                Number(sheet.Cell(row, 8), sale.Income, Money);
                Number(sheet.Cell(row, 9), sale.Cost, Money);
                Number(sheet.Cell(row, 10), sale.Fee, Money);
                Number(sheet.Cell(row, 11), sale.Result, Money);
                Number(sheet.Cell(row, 12), sale.ExemptIncome, Money);
                Number(sheet.Cell(row, 13), sale.TaxableIncome, Money);
                Number(sheet.Cell(row, 14), sale.TaxableExpenses, Money);
                sheet.Cell(row, 15).Value = sale.HeldDaysMin;
                sheet.Cell(row, 16).Value = sale.HeldDaysMax;
                sheet.Cell(row, 17).Value = TaxExportTexts.Status(sale.Status);
                row++;
            }
        }

        sheet.Columns().AdjustToContents();
    }

    private static void Lots(IXLWorksheet sheet, TaxReportItem report)
    {
        Head(sheet, "Druh", "Den prodeje", "Symbol", "Účet", "Nabyto", "Kusy", "Nabývací cena", "Držení (dní)", "Splňuje časový test");

        var row = 2;

        foreach (var section in new[] { report.Securities, report.Crypto })
        {
            foreach (var sale in section.Sales)
            {
                foreach (var lot in sale.Lots)
                {
                    sheet.Cell(row, 1).Value = TaxExportTexts.Category(section.Category);
                    Date(sheet.Cell(row, 2), sale.Day);
                    sheet.Cell(row, 3).Value = sale.Symbol;
                    sheet.Cell(row, 4).Value = sale.AccountName;
                    Date(sheet.Cell(row, 5), lot.Acquired);
                    Number(sheet.Cell(row, 6), lot.Quantity, Quantity);

                    if (lot.Cost is { } cost)
                        Number(sheet.Cell(row, 7), cost, Money);
                    else
                        sheet.Cell(row, 7).Value = "neznámá";

                    sheet.Cell(row, 8).Value = lot.HeldDays;
                    sheet.Cell(row, 9).Value = lot.Exempt ? "ano" : "ne";
                    row++;
                }
            }
        }

        sheet.Columns().AdjustToContents();
    }

    private static void Foreign(IXLWorksheet sheet, TaxReportItem report)
    {
        Head(sheet, "Země", "Hrubé příjmy", "Sražená daň", "Započtená daň");

        var row = 2;

        foreach (var country in report.Foreign.Countries)
        {
            sheet.Cell(row, 1).Value = country.Country;
            Number(sheet.Cell(row, 2), country.Gross, Money);
            Number(sheet.Cell(row, 3), country.Withheld, Money);
            Number(sheet.Cell(row, 4), country.Credit, Money);
            row++;
        }

        sheet.Columns().AdjustToContents();
    }

    private static void Head(IXLWorksheet sheet, params string[] titles)
    {
        for (var column = 0; column < titles.Length; column++)
            sheet.Cell(1, column + 1).Value = titles[column];

        sheet.Row(1).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
    }

    private static void Number(IXLCell cell, decimal value, string format)
    {
        cell.Value = value;
        cell.Style.NumberFormat.Format = format;
    }

    private static void Date(IXLCell cell, DateOnly day)
    {
        cell.Value = day.ToDateTime(TimeOnly.MinValue);
        cell.Style.NumberFormat.Format = Day;
    }
}
