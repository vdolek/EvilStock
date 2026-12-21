using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Domain.Taxes;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// A tax report as a PDF: the full one with every section, sale and lot, or the one for the tax office with the rows of
/// the return and the taxable sales. Neither names the taxpayer.
/// </summary>
internal static class TaxExportPdf
{
    private const string Font = "Inter";

    private const float DaysInMonth = 365.25f / 12;

    private static readonly CultureInfo Czech = CultureInfo.GetCultureInfo("cs-CZ");

    private static readonly Color Muted = Color.FromHex("#5B6472");

    private static readonly Color Line = Color.FromHex("#D5D9E0");

    private static readonly PdfColumn[] SummaryColumns =
    [
        new("Oblast", 3, Number: false), new("Příjmy", 2), new("Osvobozeno", 2), new("Výdaje", 2), new("Základ", 2), new("Daň", 2),
    ];

    private static readonly PdfColumn[] CountryColumns = [new("Stát", 2, Number: false), new("Hrubé příjmy", 2), new("Sražená daň", 2), new("Započtená daň", 2)];

    private static readonly PdfColumn[] GrantColumns =
    [
        new("Den", 2, Number: false), new("Účet", 3, Number: false), new("Kusy", 1.5f), new("Hodnota", 2), new("Daň a pojistné", 2),
    ];

    private static readonly PdfColumn[] TaxableColumns =
    [
        new("Den", 2, Number: false), new("Aktivum", 4, Number: false), new("Kusy", 1.5f), new("Příjem", 2), new("Výdaje", 2),
    ];

    private static readonly PdfColumn[] OfficeCountryColumns = [new("Stát", 2, Number: false), new("Hrubé příjmy", 2), new("Daň zaplacená v zahraničí", 2)];

    private static readonly PdfColumn[] FilingColumns = [new("Řádek", 3, Number: false), new("Položka", 6, Number: false), new("Kč", 2)];

    private static readonly PdfColumn[] SaleColumns =
    [
        new("Den", 1.6f, Number: false), new("Aktivum", 3, Number: false), new("Kusy", 1), new("Příjem", 1.5f), new("Výdaje", 1.5f),
        new("Výsledek", 1.5f), new("Držení", 1.8f, Number: false), new("Daňově", 1.8f, Number: false),
    ];

    private static readonly System.Threading.Lock Setup = new();

    private static bool ready;

    public static byte[] Full(TaxReportItem report, DateOnly today)
    {
        return Write(
            string.Create(CultureInfo.InvariantCulture, $"Daňový přehled investic {report.Year} · plný"),
            Subtitle(report, today, string.Create(CultureInfo.InvariantCulture, $"párování FIFO po účtech · sazba daně {report.TaxRate} %")),
            column =>
            {
                Heading(column, "Souhrn");
                Table(
                    column,
                    SummaryColumns,
                    [
                        Section("Cenné papíry (§ 10)", report.Securities),
                        Section("Kryptoaktiva (§ 10)", report.Crypto),
                        .. report.Rewards.Select(static reward => new[]
                        {
                            TaxExportTexts.Reward(reward.Kind) + " (§ 10)",
                            Money(reward.Income),
                            Money(reward.Income - reward.TaxableIncome),
                            "",
                            Money(reward.TaxableIncome),
                            Money(reward.Tax),
                        }),
                        ["Dividendy a úroky ze zahraničí (§ 8)", Money(report.Foreign.Gross), "", "", Money(report.Foreign.Gross), Money(report.Foreign.ToPay)],
                        ["Zaměstnanecké akcie (§ 7)", Money(report.Shares.Income), "", "", Money(report.Shares.Income), Money(report.Shares.Tax)],
                    ]);
                column.Item().Text($"Odhad daně a pojistného celkem: {Money(report.Estimate)}").SemiBold();

                Filing(column, report);
                Sales(column, "Prodeje cenných papírů", report.Securities);
                Sales(column, "Prodeje a směny kryptoaktiv", report.Crypto);

                if (report.Foreign.Countries.Count > 0)
                {
                    Heading(column, "Dividendy a úroky ze zahraničí");
                    Table(
                        column,
                        CountryColumns,
                        [
                            .. report.Foreign.Countries.Select(static country => new[] { country.Country, Money(country.Gross), Money(country.Withheld), Money(country.Credit) }),
                            [Bold("Celkem"), Bold(Money(report.Foreign.Gross)), Bold(Money(report.Foreign.Withheld)), Bold(Money(report.Foreign.Credit))],
                        ]);
                }

                if (report.Shares.Grants.Count > 0)
                {
                    Heading(column, "Přidělení zaměstnaneckých akcií");
                    Table(
                        column,
                        GrantColumns,
                        report.Shares.Grants
                            .Select(static grant => new[]
                            {
                                Day(grant.Day), grant.AccountName, Quantity(grant.Quantity), Money(grant.Income), grant.Tax is { } tax ? Money(tax) : "nenastaveno",
                            })
                            .ToArray());
                }
            });
    }

    public static byte[] Office(TaxReportItem report, DateOnly today)
    {
        return Write(
            string.Create(CultureInfo.InvariantCulture, $"Podklad k přiznání k dani z příjmů za rok {report.Year}"),
            Subtitle(report, today, "částky v Kč"),
            column =>
            {
                Filing(column, report);

                foreach (var section in new[] { report.Securities, report.Crypto })
                {
                    var taxable = section.Sales.Where(static sale => sale.TaxableIncome > 0).ToList();

                    if (taxable.Count == 0)
                        continue;

                    var income = taxable.Sum(static sale => sale.TaxableIncome);
                    var expenses = taxable.Sum(static sale => sale.TaxableExpenses);
                    string[][] rows =
                    [
                        .. taxable.Select(static sale => new[] { Day(sale.Day), sale.Symbol, Quantity(sale.Quantity), Money(sale.TaxableIncome), Money(sale.TaxableExpenses) }),
                        ["", Bold("Celkem"), "", Bold(Money(income)), Bold(Money(expenses))],
                    ];

                    // The return claims expenses only up to the income (§ 10 odst. 4).
                    if (expenses > income)
                        rows = [.. rows, ["", Bold("Uplatněno do výše příjmů"), "", "", Bold(Money(income))]];

                    Heading(column, section.Category == TaxCategory.Crypto ? "Rozpis zdanitelných převodů kryptoaktiv" : "Rozpis zdanitelných prodejů cenných papírů");
                    Table(column, TaxableColumns, rows);
                }

                if (report.Foreign.Countries.Count > 0)
                {
                    Heading(column, "Příjmy ze zahraničí podle států");
                    Table(
                        column,
                        OfficeCountryColumns,
                        report.Foreign.Countries.Select(static country => new[] { country.Country, Money(country.Gross), Money(country.Withheld) }).ToArray());
                }
            });
    }

    private static byte[] Write(string title, string subtitle, Action<ColumnDescriptor> content)
    {
        Prepare();

        return Document
            .Create(document => document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(36);
                page.DefaultTextStyle(static style => style.FontFamily(Font).FontSize(9));
                page.Header().Column(column =>
                {
                    column.Spacing(2);
                    column.Item().Text(title).FontSize(16).SemiBold();
                    column.Item().Text(subtitle).FontColor(Muted);
                });
                page.Content().PaddingTop(12).Column(column =>
                {
                    column.Spacing(8);
                    content(column);
                });
                page.Footer().AlignRight().Text(static text =>
                {
                    text.DefaultTextStyle(static style => style.FontColor(Muted));
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            }))
            .GeneratePdf();
    }

    /// <summary>
    /// Sets the Community licence and registers the embedded fonts, once; system fonts are not looked up.
    /// </summary>
    private static void Prepare()
    {
        lock (Setup)
        {
            if (ready)
                return;

            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = false;

            var assembly = typeof(TaxExportPdf).Assembly;

            foreach (var name in assembly.GetManifestResourceNames().Where(static name => name.EndsWith(".ttf", StringComparison.Ordinal)))
                FontManager.RegisterFontFromEmbeddedResource(assembly, name);

            ready = true;
        }
    }

    private static string Subtitle(TaxReportItem report, DateOnly today, string tail)
    {
        var rate = report.Rate == TaxRateKind.Uniform ? string.Create(CultureInfo.InvariantCulture, $"jednotný kurz {report.Year}") : "denní kurz ČNB";

        return $"Kurz: {rate} · {tail} · vytvořeno {Day(today)}";
    }

    private static void Heading(ColumnDescriptor column, string text)
    {
        column.Item().PaddingTop(8).Text(text).FontSize(11).SemiBold();
    }

    private static void Filing(ColumnDescriptor column, TaxReportItem report)
    {
        Heading(column, "Do přiznání");

        if (report.Filing.Count == 0)
        {
            column.Item().Text(string.Create(CultureInfo.InvariantCulture, $"Za rok {report.Year} se nic nevyplňuje.")).FontColor(Muted);
            return;
        }

        Table(
            column,
            FilingColumns,
            report.Filing.Select(static row => new[] { TaxExportTexts.Place(row), TaxExportTexts.Line(row.Line), Money(row.Value) }).ToArray());
    }

    private static void Sales(ColumnDescriptor column, string heading, TaxSectionItem section)
    {
        Heading(column, heading);

        if (section.Sales.Count == 0)
        {
            column.Item().Text("Žádné prodeje.").FontColor(Muted);
            return;
        }

        var rows = new List<string[]>();

        foreach (var sale in section.Sales)
        {
            rows.Add([Day(sale.Day), Bold(sale.Symbol) + " · " + sale.AccountName, Quantity(sale.Quantity), Money(sale.Income), Money(sale.Cost + sale.Fee), Money(sale.Result), Held(sale.HeldDaysMin, sale.HeldDaysMax), TaxExportTexts.Status(sale.Status)]);

            foreach (var lot in sale.Lots)
            {
                rows.Add([
                    "↳ " + Day(lot.Acquired),
                    "dávka FIFO",
                    Quantity(lot.Quantity),
                    "",
                    lot.Cost is { } cost ? Money(cost) : "neznámá",
                    "",
                    Held(lot.HeldDays, lot.HeldDays),
                    lot.Exempt ? "splňuje test" : "",
                ]);
            }
        }

        Table(column, SaleColumns, rows);
        column.Item().AlignRight().Text(
            $"Příjmy {Money(section.Income)} · osvobozeno {Money(section.Exempt)} · zdanitelné příjmy {Money(section.TaxableIncome)} · výdaje {Money(section.Expenses)} · základ {Money(section.Base)}");
    }

    private static string[] Section(string label, TaxSectionItem section)
    {
        return [label, Money(section.Income), Money(section.Exempt), Money(section.Expenses), Money(section.Base), Money(section.Tax)];
    }

    /// <summary>
    /// A table of the columns; a number column aligns right, a cell marked by <see cref="Bold"/> is bold.
    /// </summary>
    private static void Table(ColumnDescriptor column, PdfColumn[] head, IEnumerable<string[]> rows)
    {
        column.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var item in head)
                    columns.RelativeColumn(item.Width);
            });

            table.Header(header =>
            {
                foreach (var item in head)
                    Cell(header.Cell(), item.Title, item.Number).SemiBold().FontColor(Muted);
            });

            foreach (var row in rows)
            {
                for (var index = 0; index < row.Length; index++)
                {
                    var bold = row[index].Length > 0 && row[index][0] == BoldMark;
                    var text = Cell(table.Cell(), bold ? row[index][1..] : row[index], head[index].Number);

                    if (bold)
                        text.SemiBold();
                }
            }
        });
    }

    private const char BoldMark = '\u0001';

    private static string Bold(string text)
    {
        return BoldMark + text;
    }

    private static TextBlockDescriptor Cell(IContainer cell, string text, bool number)
    {
        var container = cell.BorderBottom(0.5f).BorderColor(Line).PaddingVertical(3).PaddingHorizontal(3);

        return (number ? container.AlignRight() : container).Text(text);
    }

    private static string Money(decimal value)
    {
        return string.Create(Czech, $"{value:N0} Kč");
    }

    private static string Quantity(decimal value)
    {
        return value.ToString("#,##0.########", Czech);
    }

    private static string Day(DateOnly day)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{day.Day}. {day.Month}. {day.Year}");
    }

    private static string Held(int shortest, int longest)
    {
        var from = Months(shortest);
        var to = Months(longest);

        return string.Equals(from, to, StringComparison.Ordinal) ? from : $"{from} – {to}";
    }

    private static string Months(int days)
    {
        var months = (int)(days / DaysInMonth);

        return string.Create(CultureInfo.InvariantCulture, $"{months / 12}\u00a0r\u00a0{months % 12}\u00a0m");
    }

    /// <summary>
    /// A column of a table with its relative width.
    /// </summary>
    private sealed record PdfColumn(string Title, float Width, bool Number = true);
}
