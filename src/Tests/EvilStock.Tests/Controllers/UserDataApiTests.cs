using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class UserDataApiTests
{
    private const string OtherEmail = "other@example.com";

    private const string OtherPassword = "other-testing-password";

    private static readonly Uri Accounts = new("/api/accounts", UriKind.Relative);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private EvilStockHost host = null!;

    private HttpClient owner = null!;

    private HttpClient other = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("user_data_api");

        this.host = new EvilStockHost(connectionString);
        this.owner = await this.host.CreateSignedInClient();

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            var hash = new PasswordHasher<User>().HashPassword(null!, OtherPassword);

            await context.Database.ExecuteSqlAsync($"""INSERT INTO "Users" ("Id", "Email", "PasswordHash") VALUES ({Guid.CreateVersion7()}, {OtherEmail}, {hash})""");
        }

        this.other = await this.host.CreateSignedInClient(OtherPassword, OtherEmail);
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.owner.Dispose();
        this.other.Dispose();
        await this.host.DisposeAsync();
    }

    [Test]
    public async Task AnAccountIsSeenAndChangedOnlyByItsUser()
    {
        using var created = await this.owner.PostAsJsonAsync(Accounts, new { platform = "Portu", name = "Main" });
        var account = await created.Content.ReadFromJsonAsync<AccountItem>(Json);
        var path = new Uri($"/api/accounts/{account!.Id}", UriKind.Relative);

        var listed = await this.other.GetFromJsonAsync<List<AccountItem>>(Accounts, Json);
        using var renamed = await this.other.PutAsJsonAsync(path, new { name = "Taken" });
        using var deleted = await this.other.DeleteAsync(path);
        var kept = await this.owner.GetFromJsonAsync<List<AccountItem>>(Accounts, Json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(listed, Is.Empty, "another user lists none of the accounts");
            Assert.That(renamed.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(deleted.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(kept?.Select(static item => item.Name), Is.EqualTo(["Main"]), "the owner's account stays as it was");
        }
    }
}
