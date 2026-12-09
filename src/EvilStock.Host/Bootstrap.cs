using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Host;

public static class Bootstrap
{
    public static IServiceCollection AddEvilStockHost(this IServiceCollection services)
    {
        services
            .AddOptions<HostingOptions>()
            .BindConfiguration(HostingOptions.Section)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<HostingOptions>, HostingOptionsValidator>();

        services
            .AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.Section)
            .ValidateOnStart();

        return services;
    }
}
