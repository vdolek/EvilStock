using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EvilBrains.EvilStock.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    private const string CreatedProperty = "Created";

    public DbSet<Account> Accounts => this.Set<Account>();

    public DbSet<Asset> Assets => this.Set<Asset>();

    public DbSet<BenchmarkValue> BenchmarkValues => this.Set<BenchmarkValue>();

    public DbSet<Entry> Entries => this.Set<Entry>();

    public DbSet<ImportRun> ImportRuns => this.Set<ImportRun>();

    public DbSet<KnownDevice> KnownDevices => this.Set<KnownDevice>();

    public DbSet<LoginFailure> LoginFailures => this.Set<LoginFailure>();

    public DbSet<Portfolio> Portfolios => this.Set<Portfolio>();

    public DbSet<PortfolioTag> PortfolioTags => this.Set<PortfolioTag>();

    public DbSet<Price> Prices => this.Set<Price>();

    public DbSet<RawRecord> RawRecords => this.Set<RawRecord>();

    public DbSet<RefreshToken> RefreshTokens => this.Set<RefreshToken>();

    public DbSet<ShareTaxYear> ShareTaxYears => this.Set<ShareTaxYear>();

    public DbSet<SourceKey> SourceKeys => this.Set<SourceKey>();

    public DbSet<Split> Splits => this.Set<Split>();

    public DbSet<Tag> Tags => this.Set<Tag>();

    public DbSet<Transaction> Transactions => this.Set<Transaction>();

    public DbSet<User> Users => this.Set<User>();

    public DbSet<WalletAddress> WalletAddresses => this.Set<WalletAddress>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // Amounts, quantities and prices alike.
        configurationBuilder
            .Properties<decimal>()
            .HavePrecision(38, 18);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // The values keep the declaration order, which is the order the database sorts them in.
        foreach (var type in DatabaseEnums.Types)
            modelBuilder.HasPostgresEnum(type.Name, Enum.GetNames(type));

        // An asset in use is never deleted with its quote or its entries.
        modelBuilder
            .Entity<Asset>()
            .HasOne(static asset => asset.QuoteAsset)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Entry>()
            .HasOne(static entry => entry.Asset)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Transaction>()
            .HasOne(static transaction => transaction.SubjectAsset)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Transaction>()
            .HasOne(static transaction => transaction.GrossAsset)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<Asset>()
            .HasData(
                new Asset { Id = Asset.CzkId, Kind = AssetKind.Currency, Symbol = "CZK", PriceSource = PriceSource.None },
                new Asset { Id = Asset.EurId, Kind = AssetKind.Currency, Symbol = "EUR", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Cnb, PriceSymbol = "EUR" },
                new Asset { Id = Asset.UsdId, Kind = AssetKind.Currency, Symbol = "USD", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Cnb, PriceSymbol = "USD" });

        // The database stamps Created: a write sends none and reads back what the database wrote.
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
