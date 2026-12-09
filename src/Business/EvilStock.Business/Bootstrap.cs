using EvilBrains.EvilStock.Business.Accounts;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Business.Greetings;
using EvilBrains.EvilStock.Business.Investments;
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

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IGreetingService, GreetingService>();
        services.AddScoped<IInvestmentHistoryService, InvestmentHistoryService>();

        return services;
    }
}
