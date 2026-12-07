using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvilBrains.EvilStock.Data.Migrations;

public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

        // The idempotent script keeps its history in the schema the deployment configures.
        var schema = Environment.GetEnvironmentVariable("EvilBrains__EvilStock__Database__Schema") is { Length: > 0 } configured
            ? configured
            : new DatabaseOptions().Schema;

        optionsBuilder.UseNpgsql(npgsql => npgsql.UseEvilStockMigrations(schema));

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
