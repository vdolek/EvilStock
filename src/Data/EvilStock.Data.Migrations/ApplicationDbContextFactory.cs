using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvilBrains.EvilStock.Data.Migrations;

public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();

        optionsBuilder.UseNpgsql(static npgsql => npgsql.UseEvilStockMigrations(new DatabaseOptions().Schema));

        return new ApplicationDbContext(optionsBuilder.Options);
    }
}
