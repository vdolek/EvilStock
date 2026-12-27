using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Npgsql;

namespace EvilBrains.EvilStock.Tests.Data;

public class ConnectionStringTests
{
    [Test]
    public void TheContextDisablesGssEncryption()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["EvilBrains:EvilStock:ConnectionString"] = "Host=127.0.0.1;Database=evilstock-tests" })
            .Build();

        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = "Testing" })
            .AddScoped<IUserContext, TestUserContext>()
            .AddEvilStockData();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var connectionString = new NpgsqlConnectionStringBuilder(context.Database.GetConnectionString());

        Assert.That(
            connectionString.GssEncryptionMode,
            Is.EqualTo(GssEncryptionMode.Disable),
            "the connection must not probe GSS encryption, which loads a native library the Alpine image lacks");
    }
}
