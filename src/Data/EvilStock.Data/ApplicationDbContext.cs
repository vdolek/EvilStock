using EvilBrains.EvilStock.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EvilBrains.EvilStock.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    private const string CreatedProperty = "Created";

    public DbSet<Greeting> Greetings => this.Set<Greeting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureCreated(modelBuilder);
    }

    /// <summary>
    /// The database stamps <c>Created</c>: a write sends none and reads back what the database wrote.
    /// </summary>
    private static void ConfigureCreated(ModelBuilder modelBuilder)
    {
        var properties = modelBuilder.Model
            .GetEntityTypes()
            .Select(static entityType => entityType.FindDeclaredProperty(CreatedProperty))
            .OfType<IMutableProperty>()
            .Where(static property => property.ClrType == typeof(DateTime));

        foreach (var property in properties)
        {
            property.SetDefaultValueSql("now()");
            property.ValueGenerated = ValueGenerated.OnAdd;
            property.SetBeforeSaveBehavior(PropertySaveBehavior.Ignore);
            property.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
        }
    }
}
