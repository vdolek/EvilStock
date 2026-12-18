using System.Text;
using ClosedXML.Excel;
using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Business.Taxes;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class TaxExportTests
{
    [Test]
    public void TheCsvUsesDecimalCommasQuotesSeparatorsKeepsFormulasAsTextAndListsTheLots()
    {
        var csv = Encoding.UTF8.GetString(TaxExportCsv.Write(Report(Sale("=HYPERLINK(\"x\")", "A;B", 1234.5m))));
        var line = csv.Split("\r\n")[1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(csv, Does.StartWith("\uFEFFDruh;"), "a spreadsheet reads UTF-8 by its byte order mark");
            Assert.That(line, Does.Contain(";\"'=HYPERLINK(\"\"x\"\")\";"), "a text read as a formula starts with an apostrophe");
            Assert.That(line, Does.Contain(";\"A;B\";"));
            Assert.That(line, Does.Contain(";1234,5;"));
            Assert.That(csv.Split("\r\n")[2], Does.StartWith("Cenné papíry;2026-05-01;Dávka;ACME;").And.Contain(";2026-01-21;2;;1000;"), "a lot follows its sale");
        }
    }

    [Test]
    public void TheWorkbookHoldsAmountsAsNumbers()
    {
        using var stream = new MemoryStream(TaxExportXlsx.Write(Report(Sale("Acme", "Invest", 1234.5m))));
        using var workbook = new XLWorkbook(stream);
        var sales = workbook.Worksheet("Prodeje");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sales.Cell(2, 8).Value.IsNumber, Is.True);
            Assert.That(sales.Cell(2, 8).GetValue<decimal>(), Is.EqualTo(1234.5m));
            Assert.That(sales.Cell(2, 2).Value.IsDateTime, Is.True);
        }
    }

    private static TaxSaleItem Sale(string name, string accountName, decimal income)
    {
        return new TaxSaleItem
        {
            TransactionId = Guid.CreateVersion7(),
            Day = new DateOnly(2026, 5, 1),
            Kind = TaxDisposalKind.Sale,
            AssetKey = "stock-ACME",
            Symbol = "ACME",
            Name = name,
            AccountId = Guid.CreateVersion7(),
            AccountName = accountName,
            Platform = Platform.Trading212,
            PortfolioId = Guid.CreateVersion7(),
            Quantity = 2,
            Income = income,
            Cost = 1000,
            Fee = 0,
            Result = income - 1000,
            ExemptIncome = income,
            TaxableIncome = 0,
            TaxableExpenses = 0,
            HeldDaysMin = 100,
            HeldDaysMax = 100,
            Status = TaxSaleStatus.ExemptLimit,
            Lots = [new TaxSaleLotItem { Acquired = new DateOnly(2026, 1, 21), Quantity = 2, Cost = 1000, HeldDays = 100, Exempt = false }],
        };
    }

    private static TaxReportItem Report(TaxSaleItem sale)
    {
        return new TaxReportItem
        {
            Years = [2026],
            Year = 2026,
            YearOpen = true,
            Rate = TaxRateKind.Daily,
            TaxRate = 23,
            RateOptions = [],
            Securities = Section(TaxCategory.Securities, [sale]),
            Crypto = Section(TaxCategory.Crypto, []),
            Foreign = new TaxForeignItem { Gross = 0, Withheld = 0, Credit = 0, Tax = 0, ToPay = 0, Countries = [] },
            Shares = new TaxSharesItem { Income = 0, Tax = 0, Grants = [] },
            Filing = [],
            Warnings = [],
            Estimate = 0,
        };
    }

    private static TaxSectionItem Section(TaxCategory category, TaxSaleItem[] sales)
    {
        return new TaxSectionItem
        {
            Category = category,
            Income = 0,
            LimitIncome = 0,
            Limit = 100_000,
            WithinLimit = true,
            Exempt = 0,
            TaxableIncome = 0,
            Expenses = 0,
            Base = 0,
            Tax = 0,
            Sales = sales,
        };
    }
}
