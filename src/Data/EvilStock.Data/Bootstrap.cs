using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EvilBrains.EvilStock.Data;

public static class Bootstrap
{
    public static IServiceCollection AddEvilStockData(this IServiceCollection services)
    {
        services
            .AddOptions<DataOptions>()
            .BindConfiguration(DataOptions.Section)
            .Validate(static options => !string.IsNullOrWhiteSpace(options.ConnectionString), $"{DataOptions.Section}:{nameof(DataOptions.ConnectionString)} is not set.");

        services
            .AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.Section)
            .Validate(static options => !string.IsNullOrWhiteSpace(options.Schema), $"{DatabaseOptions.Section}:{nameof(DatabaseOptions.Schema)} is empty.");

        services.AddDbContext<ApplicationDbContext>(
            static (serviceProvider, options) =>
            {
                var data = serviceProvider.GetRequiredService<IOptions<DataOptions>>();
                var database = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>();

                // Unqualified names in the model and the migrations resolve to the configured schema, quoted to keep its case.
                var searchPath = $"\"{database.Value.Schema.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
                var connectionString = new NpgsqlConnectionStringBuilder(data.Value.ConnectionString) { SearchPath = searchPath };

                options.UseNpgsql(connectionString.ConnectionString, npgsql => npgsql.UseEvilStockMigrations(database.Value.Schema));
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
