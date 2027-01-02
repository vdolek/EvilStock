using System.Linq.Expressions;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EvilBrains.EvilStock.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, IUserContext userContext) : DbContext(options)
{
    /// <summary>
    /// The query filter that keeps a user to their own rows.
    /// </summary>
    public const string UserFilter = "User";

    private const string CreatedProperty = "Created";

    private readonly IUserContext userContext = userContext;

    public DbSet<Account> Accounts => this.Set<Account>();

    public DbSet<Asset> Assets => this.Set<Asset>();

    public DbSet<BenchmarkValue> BenchmarkValues => this.Set<BenchmarkValue>();

    public DbSet<CorporateEvent> CorporateEvents => this.Set<CorporateEvent>();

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

    public DbSet<TaxYearRate> TaxYearRates => this.Set<TaxYearRate>();

    public DbSet<Transaction> Transactions => this.Set<Transaction>();

    public DbSet<User> Users => this.Set<User>();

    public DbSet<UserSetting> UserSettings => this.Set<UserSetting>();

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

        this.ConfigureUsers(modelBuilder);
        ConfigureUserKeys(modelBuilder);
        ConfigureAccountRelations(modelBuilder);
        ConfigurePortfolioRelations(modelBuilder);
        ConfigureCorporateEvents(modelBuilder);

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

    // Without a user, as at startup or in a price download, a user row is never read.
    private void ConfigureUsers(ModelBuilder modelBuilder)
    {
        Expression<Func<Guid?>> current = () => this.userContext.UserIdOrDefault;

        var entityTypes = modelBuilder.Model
            .GetEntityTypes()
            .Where(static type => typeof(IUserEntity).IsAssignableFrom(type.ClrType))
            .ToList();

        foreach (var entityType in entityTypes)
        {
            var row = Expression.Parameter(entityType.ClrType, "row");
            var userId = Expression.Convert(Expression.Property(row, nameof(IUserEntity.UserId)), typeof(Guid?));
            var filter = Expression.Equal(userId, current.Body);

            var entity = modelBuilder.Entity(entityType.ClrType);

            entity.HasQueryFilter(UserFilter, Expression.Lambda(filter, row));

            // An update or a delete matches the user too, which the query filter does not reach.
            entity.Property(nameof(IUserEntity.UserId)).IsConcurrencyToken();
            entity
                .HasOne(typeof(User))
                .WithMany()
                .HasForeignKey(nameof(IUserEntity.UserId))
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    // A required reference between two user rows carries the user in its key, so the database refuses a row of one
    // user under another's. The optional references and those to an import run stay on the id alone.
    private static void ConfigureUserKeys(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>().HasAlternateKey(static account => new { account.UserId, account.Id });
        modelBuilder.Entity<Portfolio>().HasAlternateKey(static portfolio => new { portfolio.UserId, portfolio.Id });
        modelBuilder.Entity<Transaction>().HasAlternateKey(static transaction => new { transaction.UserId, transaction.Id });
        modelBuilder.Entity<Tag>().HasAlternateKey(static tag => new { tag.UserId, tag.Id });
        modelBuilder.Entity<CorporateEvent>().HasAlternateKey(static entered => new { entered.UserId, entered.Id });
    }

    private static void ConfigureAccountRelations(ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<Portfolio>()
            .HasOne(static portfolio => portfolio.Account)
            .WithMany(static account => account.Portfolios)
            .HasForeignKey(static portfolio => new { portfolio.UserId, portfolio.AccountId })
            .HasPrincipalKey(static account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<WalletAddress>()
            .HasOne(static address => address.Account)
            .WithMany()
            .HasForeignKey(static address => new { address.UserId, address.AccountId })
            .HasPrincipalKey(static account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<ShareTaxYear>()
            .HasOne(static year => year.Account)
            .WithMany()
            .HasForeignKey(static year => new { year.UserId, year.AccountId })
            .HasPrincipalKey(static account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigureCorporateEvents(ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<CorporateEvent>()
            .HasOne(static entered => entered.Account)
            .WithMany()
            .HasForeignKey(static entered => new { entered.UserId, entered.AccountId })
            .HasPrincipalKey(static account => new { account.UserId, account.Id })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<CorporateEvent>()
            .HasOne(static entered => entered.FromAsset)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder
            .Entity<CorporateEvent>()
            .HasOne(static entered => entered.ToAsset)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        // Deleting an event takes its transactions.
        modelBuilder
            .Entity<Transaction>()
            .HasOne(static transaction => transaction.CorporateEvent)
            .WithMany()
            .HasForeignKey(static transaction => new { transaction.UserId, transaction.CorporateEventId })
            .HasPrincipalKey(static entered => new { entered.UserId, entered.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }

    private static void ConfigurePortfolioRelations(ModelBuilder modelBuilder)
    {
        modelBuilder
            .Entity<Transaction>()
            .HasOne(static transaction => transaction.Portfolio)
            .WithMany()
            .HasForeignKey(static transaction => new { transaction.UserId, transaction.PortfolioId })
            .HasPrincipalKey(static portfolio => new { portfolio.UserId, portfolio.Id })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Entry>()
            .HasOne(static entry => entry.Transaction)
            .WithMany(static transaction => transaction.Entries)
            .HasForeignKey(static entry => new { entry.UserId, entry.TransactionId })
            .HasPrincipalKey(static transaction => new { transaction.UserId, transaction.Id })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<PortfolioTag>()
            .HasOne(static link => link.Portfolio)
            .WithMany()
            .HasForeignKey(static link => new { link.UserId, link.PortfolioId })
            .HasPrincipalKey(static portfolio => new { portfolio.UserId, portfolio.Id })
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<PortfolioTag>()
            .HasOne(static link => link.Tag)
            .WithMany(static tag => tag.Portfolios)
            .HasForeignKey(static link => new { link.UserId, link.TagId })
            .HasPrincipalKey(static tag => new { tag.UserId, tag.Id })
            .OnDelete(DeleteBehavior.Cascade);
    }
}
