using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Business.Greetings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business;

public static class Bootstrap
{
    public static IServiceCollection AddEvilStockBusiness(this IServiceCollection services)
    {
        services
            .AddOptions<AuthOptions>()
            .BindConfiguration(AuthOptions.Section, static options => options.ErrorOnUnknownConfiguration = true);

        services.AddSingleton<IValidateOptions<AuthOptions>, AuthOptionsValidator>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IGreetingService, GreetingService>();

        return services;
    }
}
