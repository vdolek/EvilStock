using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EvilBrains.EvilStock.Data;

public static class Bootstrap
{
    public const string ConnectionStringKey = "EvilBrains:EvilStock:ConnectionString";

    public static IServiceCollection AddEvilStockData(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>(
            static (serviceProvider, options) =>
            {
                var configuration = serviceProvider.GetRequiredService<IConfiguration>();
                var connectionString = configuration[ConnectionStringKey] ?? throw new InvalidOperationException($"{ConnectionStringKey} is not set.");

                options.UseNpgsql(connectionString, static npgsql => npgsql.UseEvilStockMigrations());
                options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);

                var environment = serviceProvider.GetRequiredService<IHostEnvironment>();
                if (environment.IsDevelopment())
                {
                    options.EnableSensitiveDataLogging();
                    options.EnableDetailedErrors();
                }
            });

        services.AddScoped<IDatabaseMigrator, DatabaseMigrator>();

        return services;
    }

    public static IHealthChecksBuilder AddEvilStockDataHealthChecks(this IHealthChecksBuilder builder, params string[] tags)
    {
        builder.AddDbContextCheck<ApplicationDbContext>("database", tags: tags);

        return builder;
    }

    public static async Task MigrateEvilStockDatabase(this IHost host, CancellationToken token)
    {
        await using var scope = host.Services.CreateAsyncScope();

        var migrator = scope.ServiceProvider.GetRequiredService<IDatabaseMigrator>();
        await migrator.Migrate(token);
    }
}
