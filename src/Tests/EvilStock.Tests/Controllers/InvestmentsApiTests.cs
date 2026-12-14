using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Api.Contract.Tags;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Tags;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class InvestmentsApiTests
{
    private static readonly Uri Accounts = new("/api/accounts", UriKind.Relative);

    private static readonly Uri Tags = new("/api/tags", UriKind.Relative);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("investments_api");

        this.host = new EvilStockHost(connectionString);
        this.client = await this.host.CreateSignedInClient();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.client.Dispose();
        await this.host.DisposeAsync();
    }

    [Test]
    public async Task ACreatedAccountIsListed()
    {
        using var created = await this.client.PostAsJsonAsync(Accounts, new { platform = "Portu", name = "Main" });

        var item = await created.Content.ReadFromJsonAsync<AccountItem>(Json);
        var items = await this.client.GetFromJsonAsync<List<AccountItem>>(Accounts, Json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(items?.Select(static account => account.Id), Does.Contain(item?.Id));
        }
    }

    [Test]
    public async Task ATagNameIsLimitedWithoutItsSurroundingSpaces()
    {
        var name = new string('a', TagName.MaxLength);

        using var created = await this.client.PostAsJsonAsync(Tags, new { name = $"  {name}  " });
        using var tooLong = await this.client.PostAsJsonAsync(Tags, new { name = name + "b" });

        var item = await created.Content.ReadFromJsonAsync<TagItem>(Json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), "the limit counts the trimmed name");
            Assert.That(item?.Name, Is.EqualTo(name));
            Assert.That(tooLong.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        }
    }

    [TestCase("""{ "platform": 99, "name": "Main" }""")]
    [TestCase("""{ "name": "Main" }""")]
    public async Task AnInvalidAccountIsABadRequest(string json)
    {
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await this.client.PostAsync(Accounts, content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task APortuFileIsUploadedAsAFormAndABadRowIsABadRequest()
    {
        using var created = await this.client.PostAsJsonAsync(Accounts, new { platform = "Portu", name = "Upload" });
        var account = await created.Content.ReadFromJsonAsync<AccountItem>(Json);
        var imports = new Uri($"/api/accounts/{account?.Id}/portu-imports", UriKind.Relative);

        using var good = await this.client.PostAsync(imports, PortuForm("05.01.2026;Uploaded;Vklad z bankovního účtu;;;;;;100,00;CZK;;"));
        using var bad = await this.client.PostAsync(imports, PortuForm("05.01.2026;Uploaded;Úrok;;;;;;1,00;CZK;;"));

        var item = await good.Content.ReadFromJsonAsync<PortuImportItem>(Json);
        using var problem = JsonDocument.Parse(await bad.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(good.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(item?.NewTransactions, Is.EqualTo(1));
            Assert.That(bad.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(bad.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(problem.RootElement.GetProperty("errors").GetProperty("file")[0].GetString(), Does.StartWith("Řádek 2"), "the problem names the refused line under the file");
        }
    }

    private static MultipartFormDataContent PortuForm(string row)
    {
        var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(PortuCsv.Header + "\r\n" + row + "\r\n"));

        return new MultipartFormDataContent { { file, "file", "portu.csv" } };
    }
}
