using EvilBrains.EvilStock.Api.Contract.Greetings;
using EvilBrains.EvilStock.Tests.Data;
using Npgsql;

namespace EvilBrains.EvilStock.Tests.Hosting;

public class DatabaseSchemaTests
{
    private static readonly Uri Greetings = new("/api/greetings", UriKind.Relative);

    [Test]
    public async Task TheHostKeepsEveryTableInTheConfiguredSchema()
    {
        var connectionString = await TestDatabase.CreateDatabase("schema_configured");
        await Execute(connectionString, "CREATE SCHEMA \"EvilStock\"");

        await using (var host = new EvilStockHost(connectionString, "EvilStock"))
        {
            using var client = host.CreateClient();
            using var created = await client.PostAsJsonAsync(Greetings, new GreetingCreate { Text = "Ahoj" });
            created.EnsureSuccessStatusCode();
        }

        // A second start finds the history in the schema and applies nothing again.
        await using var restarted = new EvilStockHost(connectionString, "EvilStock");
        using var restartedClient = restarted.CreateClient();
        var greetings = await restartedClient.GetFromJsonAsync<List<GreetingItem>>(Greetings);

        var tables = await Tables(connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(tables, Is.EquivalentTo(["EvilStock._MigrationsHistory", "EvilStock.Greetings"]), "every table, the history included, lives in the configured schema");
            Assert.That(greetings?.Select(static greeting => greeting.Text), Is.EqualTo(["Ahoj"]));
        }
    }

    [Test]
    public async Task AMissingSchemaStopsTheHost()
    {
        var connectionString = await TestDatabase.CreateDatabase("schema_missing");

        await using var host = new EvilStockHost(connectionString, "missing");

        Assert.That(() => host.CreateClient(), Throws.InvalidOperationException.With.Message.Contains("\"missing\""), "the host never creates the schema itself");
        Assert.That(await Tables(connectionString), Is.Empty, "nothing lands in another schema");
    }

    private static async Task Execute(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<List<string>> Tables(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema')",
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        var tables = new List<string>();
        while (await reader.ReadAsync())
            tables.Add(reader.GetString(0));

        return tables;
    }
}
