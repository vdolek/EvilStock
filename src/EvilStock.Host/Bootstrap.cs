using Microsoft.AspNetCore.ResponseCompression;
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

        services.AddResponseCompression(
            static options =>
            {
                // Safe while the auth cookies are SameSite=Strict: another site cannot send a signed-in request.
                options.EnableForHttps = true;
                options.MimeTypes = ["application/json", "application/problem+json"];
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
            });

        return services;
    }
}
