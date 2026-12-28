using EvilBrains.EvilStock.Data.Interceptors;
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

        services.AddScoped<UserWriteInterceptor>();

        services.AddDbContext<ApplicationDbContext>(
            static (serviceProvider, options) =>
            {
                var data = serviceProvider.GetRequiredService<IOptions<DataOptions>>();

                // Npgsql would otherwise probe GSS encryption, which loads a native library the Alpine image lacks.
                var connection = new NpgsqlConnectionStringBuilder(data.Value.ConnectionString) { GssEncryptionMode = GssEncryptionMode.Disable };

                options.UseNpgsql(
                    connection.ConnectionString,
                    static npgsql =>
                    {
                        npgsql.UseEvilStockMigrations();

                        // The event lands in the log store as an entry of its own for every query.
                        npgsql.ConfigureDataSource(
                            static source => source.ConfigureTracing(
                                static tracing => tracing
                                    .EnableFirstResponseEvent(false)
                                    .ConfigureCommandSpanNameProvider(static command => SqlSpanName.Of(command.CommandText))
                                    .ConfigureBatchSpanNameProvider(SqlSpanName.Of)));
                    });
                options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
                options.AddInterceptors(serviceProvider.GetRequiredService<UserWriteInterceptor>());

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
