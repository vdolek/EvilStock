using EvilBrains.EvilStock.Business.Accounts;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business;

public static class Bootstrap
{
    private const int SourceMaxResponse = 10 * 1024 * 1024;

    private static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddEvilStockBusiness(this IServiceCollection services)
    {
        services
            .AddOptions<AuthOptions>()
            .BindConfiguration(AuthOptions.Section, static options => options.ErrorOnUnknownConfiguration = true);

        services.AddSingleton<IValidateOptions<AuthOptions>, AuthOptionsValidator>();

        services.AddScoped<IDistributedLock, PostgresDistributedLock>();
        services.AddSingleton<PriceDownloadSignal>();

        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IImportRunService, ImportRunService>();
        services.AddScoped<IInvestmentHistoryService, InvestmentHistoryService>();
        services.AddScoped<IPortuImportService, PortuImportService>();
        services.AddScoped<PortuTransferPairing>();
        services.AddScoped<IPriceDownloadService, PriceDownloadService>();

        services.AddHttpClient<ICnbClient, CnbClient>(static http =>
        {
            http.BaseAddress = new Uri("https://api.cnb.cz/");
            http.Timeout = SourceTimeout;
            http.MaxResponseContentBufferSize = SourceMaxResponse;
        });

        // Yahoo answers only a client that names itself.
        services.AddHttpClient<IYahooClient, YahooClient>(static http =>
        {
            http.BaseAddress = new Uri("https://query1.finance.yahoo.com/");
            http.Timeout = SourceTimeout;
            http.MaxResponseContentBufferSize = SourceMaxResponse;
            http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
        });

        return services;
    }

    /// <summary>
    /// The background download; the build-time OpenAPI generation leaves it out.
    /// </summary>
    public static IServiceCollection AddEvilStockPriceDownloads(this IServiceCollection services)
    {
        services
            .AddOptions<DownloadOptions>()
            .BindConfiguration(DownloadOptions.Section, static options => options.ErrorOnUnknownConfiguration = true)
            .Validate(
                static options => options.Interval >= TimeSpan.FromMinutes(1) && options.Interval <= TimeSpan.FromHours(1),
                $"{DownloadOptions.Section}:{nameof(DownloadOptions.Interval)} is not between a minute and an hour.")
            .ValidateOnStart();

        services.AddHostedService<PriceDownloadWorker>();

        return services;
    }
}
