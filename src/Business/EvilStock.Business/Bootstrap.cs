using EvilBrains.EvilStock.Business.Greetings;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilStock.Business;

public static class Bootstrap
{
    public static IServiceCollection AddEvilStockBusiness(this IServiceCollection services)
    {
        services.AddScoped<IGreetingService, GreetingService>();

        return services;
    }
}
