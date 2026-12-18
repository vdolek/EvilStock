using System.Net;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class TaxReportApiTests
{
    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("tax_report_api");

        this.host = new EvilStockHost(connectionString);
        this.client = await this.host.CreateSignedInClient();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.client.Dispose();
        await this.host.DisposeAsync();
    }

    [TestCase("Csv", "text/csv", ".csv")]
    [TestCase("Xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", ".xlsx")]
    [TestCase("FullPdf", "application/pdf", "-plny.pdf")]
    [TestCase("OfficePdf", "application/pdf", "-pro-urad.pdf")]
    public async Task AnExportIsAFileOfItsFormat(string format, string contentType, string extension)
    {
        using var response = await this.client.GetAsync(new Uri("/api/tax-report/export?format=" + format, UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo(contentType));
            Assert.That(response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName, Does.EndWith(extension));
        }
    }

    [TestCase("", TestName = "An export without a format is a bad request")]
    [TestCase("format=Html", TestName = "An export of an unknown format is a bad request")]
    [TestCase("format=Csv&year=1990", TestName = "An export of a year without a report is a bad request")]
    public async Task ARefusedExportIsABadRequest(string query)
    {
        using var response = await this.client.GetAsync(new Uri("/api/tax-report/export?" + query, UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
