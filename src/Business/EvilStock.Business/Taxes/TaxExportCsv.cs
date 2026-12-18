using System.Text;
using EvilBrains.EvilStock.Api.Contract.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// The sales of a tax report as CSV for a Czech spreadsheet: semicolons, decimal commas, UTF-8 with a byte order mark.
/// Each sale is followed by a row of each lot it took, with the lot's columns only.
/// </summary>
internal static class TaxExportCsv
{
    private const char Separator = ';';

    private static readonly CultureInfo Czech = CultureInfo.GetCultureInfo("cs-CZ");

    private static readonly string[] Header =
    [
        "Druh", "Den", "Typ", "Symbol", "Název", "Účet", "Nabyto", "Kusy", "Příjem", "Nabývací cena", "Poplatky", "Výsledek",
        "Osvobozený příjem", "Zdanitelný příjem", "Výdaje", "Držení od (dní)", "Držení do (dní)", "Daňově",
    ];

    public static byte[] Write(TaxReportItem report)
    {
        var text = new StringBuilder();

        Line(text, Header);

        foreach (var section in new[] { report.Securities, report.Crypto })
        {
            foreach (var sale in section.Sales)
            {
                Line(
                    text,
                    [
                        TaxExportTexts.Category(section.Category),
                        Day(sale.Day),
                        TaxExportTexts.Kind(sale.Kind),
                        Text(sale.Symbol),
                        Text(sale.Name ?? ""),
                        Text(sale.AccountName),
                        "",
                        Number(sale.Quantity),
                        Number(sale.Income),
                        Number(sale.Cost),
                        Number(sale.Fee),
                        Number(sale.Result),
                        Number(sale.ExemptIncome),
                        Number(sale.TaxableIncome),
                        Number(sale.TaxableExpenses),
                        sale.HeldDaysMin.ToString(CultureInfo.InvariantCulture),
                        sale.HeldDaysMax.ToString(CultureInfo.InvariantCulture),
                        TaxExportTexts.Status(sale.Status),
                    ]);

                foreach (var lot in sale.Lots)
                {
                    var held = lot.HeldDays.ToString(CultureInfo.InvariantCulture);

                    Line(
                        text,
                        [
                            TaxExportTexts.Category(section.Category),
                            Day(sale.Day),
                            "Dávka",
                            Text(sale.Symbol),
                            Text(sale.Name ?? ""),
                            Text(sale.AccountName),
                            Day(lot.Acquired),
                            Number(lot.Quantity),
                            "",
                            lot.Cost is { } cost ? Number(cost) : "neznámá",
                            "", "", "", "", "",
                            held,
                            held,
                            lot.Exempt ? "Splňuje časový test" : "Nesplňuje časový test",
                        ]);
                }
            }
        }

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static void Line(StringBuilder text, string[] fields)
    {
        text.AppendJoin(Separator, fields.Select(Quoted)).Append("\r\n");
    }

    private static string Quoted(string field)
    {
        return field.AsSpan().IndexOfAny(";\"\r\n") < 0 ? field : $"\"{field.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    /// <summary>
    /// A text a spreadsheet would read as a formula starts with an apostrophe.
    /// </summary>
    private static string Text(string value)
    {
        return value.Length > 0 && "=+-@\t\r".Contains(value[0], StringComparison.Ordinal) ? $"'{value}" : value;
    }

    private static string Day(DateOnly day)
    {
        return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private static string Number(decimal value)
    {
        return value.ToString("0.##########", Czech);
    }
}
