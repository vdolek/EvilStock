using EvilBrains.EvilStock.Business.Accounts;
using EvilBrains.EvilStock.Business.Allocations;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Business.Benchmarks;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Incomes;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Prices.Cnb;
using EvilBrains.EvilStock.Business.Prices.Csu;
using EvilBrains.EvilStock.Business.Prices.Yahoo;
using EvilBrains.EvilStock.Business.Projections;
using EvilBrains.EvilStock.Business.Revolut;
using EvilBrains.EvilStock.Business.Settings;
using EvilBrains.EvilStock.Business.Shares;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Sources;
using EvilBrains.EvilStock.Business.Stocks;
using EvilBrains.EvilStock.Business.Tags;
using EvilBrains.EvilStock.Business.Taxes;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Business.Transactions;
using EvilBrains.EvilStock.Business.Transfers;
using EvilBrains.EvilStock.Business.Trezor;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.Bitcoin;
using EvilBrains.EvilStock.Business.Wallets.NodeReal;
using EvilBrains.EvilStock.Business.Wallets.Solana;
using EvilBrains.EvilStock.Business.Wallets.Xrp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business;

public static class Bootstrap
{
    private const int SourceMaxResponse = 10 * 1024 * 1024;

    private const int Trading212MaxResponse = 32 * 1024 * 1024;

    private static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddEvilStockBusiness(this IServiceCollection services)
    {
        services
            .AddOptions<AuthOptions>()
            .BindConfiguration(AuthOptions.Section, static options => options.ErrorOnUnknownConfiguration = true);

        services.AddSingleton<IValidateOptions<AuthOptions>, AuthOptionsValidator>();

        services.AddScoped<IDistributedLock, PostgresDistributedLock>();
        services.AddSingleton<IPriceDownloadSignal, PriceDownloadSignal>();
        services.AddSingleton<ITrading212DownloadSignal, Trading212DownloadSignal>();

        services
            .AddOptions<Trading212Options>()
            .BindConfiguration(Trading212Options.Section, static options => options.ErrorOnUnknownConfiguration = true);

        services.AddSingleton<IValidateOptions<Trading212Options>, Trading212OptionsValidator>();

        services
            .AddOptions<SourceKeyOptions>()
            .BindConfiguration(SourceKeyOptions.Section, static options => options.ErrorOnUnknownConfiguration = true)
            .Validate(SourceKeyOptions.IsValid, $"{SourceKeyOptions.Section}:{nameof(SourceKeyOptions.EncryptionKey)} is not {SourceKeyOptions.KeyBytes} bytes in Base64.")
            .ValidateOnStart();

        services.AddSingleton<ISourceKeyCipher, SourceKeyCipher>();
        services.AddScoped<ISourceKeyStore, SourceKeyStore>();

        AddFeatures(services);
        AddWallets(services);
        AddPriceClients(services);

        // Only the configured host gets the key; the answers are read in full, the instruments run to megabytes.
        services.AddHttpClient<ITrading212Client, Trading212Client>(static (provider, http) =>
        {
            var settings = provider.GetRequiredService<IOptions<Trading212Options>>().Value;

            http.BaseAddress = settings.BaseUrl;
            http.Timeout = SourceTimeout;
            http.MaxResponseContentBufferSize = Trading212MaxResponse;
        })
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler { AllowAutoRedirect = false });

        return services;
    }

    /// <summary>
    /// The wallet download. The path of a request to a source holds an address or the NodeReal key: the clients log
    /// nothing and follow no redirect.
    /// </summary>
    private static void AddPriceClients(IServiceCollection services)
    {
        services.AddHttpClient<ICnbClient, CnbClient>(static http =>
        {
            http.BaseAddress = new Uri("https://api.cnb.cz/");
            http.Timeout = SourceTimeout;
            http.MaxResponseContentBufferSize = SourceMaxResponse;
        });

        services.AddHttpClient<ICsuClient, CsuClient>(static http =>
        {
            http.BaseAddress = new Uri("https://data.csu.gov.cz/");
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
    }

    private static void AddWallets(IServiceCollection services)
    {
        services
            .AddOptions<WalletOptions>()
            .BindConfiguration(WalletOptions.Section, static options => options.ErrorOnUnknownConfiguration = true)
            .Validate(
                static options => options.Interval >= TimeSpan.FromMinutes(15) && options.Interval <= TimeSpan.FromDays(1),
                $"{WalletOptions.Section}:{nameof(WalletOptions.Interval)} is not between 15 minutes and a day.")
            .Validate(
                static options => options.RequestSpacing >= TimeSpan.Zero && options.RequestSpacing <= TimeSpan.FromSeconds(10),
                $"{WalletOptions.Section}:{nameof(WalletOptions.RequestSpacing)} is not between nothing and 10 seconds.");

        services.AddSingleton<IWalletDownloadSignal, WalletDownloadSignal>();
        services.AddSingleton<IWalletRequestSpacing, WalletRequestSpacing>();
        services.AddTransient<WalletSpacingHandler>();

        AddWalletClient<IEsploraClient, EsploraClient>(services, WalletHosts.Blockstream);
        AddWalletClient<ISolanaClient, SolanaClient>(services, WalletHosts.Solana);
        AddWalletClient<IXrplClient, XrplClient>(services, WalletHosts.Xrpl);
        AddWalletClient<INodeRealClient, NodeRealClient>(services, host: null);

        services.AddScoped<IWalletReader, BitcoinReader>();
        services.AddScoped<IWalletReader>(static provider => ReaderOf(provider, NodeRealChain.Ethereum));
        services.AddScoped<IWalletReader, SolanaReader>();
        services.AddScoped<IWalletReader, XrpReader>();
        services.AddScoped<IWalletReader>(static provider => ReaderOf(provider, NodeRealChain.BnbSmartChain));
    }

    private static NodeRealReader ReaderOf(IServiceProvider provider, NodeRealChain chain)
    {
        return new NodeRealReader(chain, provider.GetRequiredService<INodeRealClient>(), provider.GetRequiredService<ISourceKeyStore>());
    }

    /// <summary>
    /// A client of a wallet source; one without a host names the whole address of each request.
    /// </summary>
    private static void AddWalletClient<TClient, TImplementation>(IServiceCollection services, Uri? host)
        where TClient : class
        where TImplementation : class, TClient
    {
        services
            .AddHttpClient<TClient, TImplementation>(http =>
            {
                http.BaseAddress = host;
                http.Timeout = SourceTimeout;
                http.MaxResponseContentBufferSize = WalletSpacingHandler.MaxResponse;
            })
            .ConfigurePrimaryHttpMessageHandler(static () => new SocketsHttpHandler { AllowAutoRedirect = false })
            .AddHttpMessageHandler<WalletSpacingHandler>()
            .RemoveAllLoggers();
    }

    private static void AddFeatures(IServiceCollection services)
    {
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAccountDeletionService, AccountDeletionService>();
        services.AddScoped<IAnyCoinImportService, AnyCoinImportService>();
        services.AddScoped<IAnyCoinPurchasePairing, AnyCoinPurchasePairing>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IBenchmarkDownloader, BenchmarkDownloader>();
        services.AddScoped<IBenchmarkService, BenchmarkService>();
        services.AddScoped<ICryptoTransferPairing, CryptoTransferPairing>();
        services.AddScoped<IImportRunService, ImportRunService>();
        services.AddScoped<ISourceKeyService, SourceKeyService>();
        services.AddScoped<ISourceStatusService, SourceStatusService>();
        services.AddScoped<IImportRunRecorder, ImportRunRecorder>();
        services.AddScoped<IInvestmentHistoryService, InvestmentHistoryService>();
        services.AddScoped<IProjectionService, ProjectionService>();
        services.AddScoped<IAllocationService, AllocationService>();
        services.AddScoped<IIncomeService, IncomeService>();
        services.AddScoped<IAssetHoldingService, AssetHoldingService>();
        services.AddScoped<IAssetDetailService, AssetDetailService>();
        services.AddScoped<ITransactionListService, TransactionListService>();
        services.AddScoped<IPortuImportService, PortuImportService>();
        services.AddScoped<IPortuTransferPairing, PortuTransferPairing>();
        services.AddScoped<IPriceDownloadService, PriceDownloadService>();
        services.AddScoped<IRevolutImportService, RevolutImportService>();
        services.AddScoped<IShareEntryService, ShareEntryService>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<IShareTaxYearService, ShareTaxYearService>();
        services.AddScoped<ITaxReportService, TaxReportService>();
        services.AddScoped<ITaxExportService, TaxExportService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IUserSettingStore, UserSettingStore>();
        services.AddScoped<IUserSettingService, UserSettingService>();
        services.AddScoped<ITrading212DownloadService, Trading212DownloadService>();
        services.AddScoped<ITransferDecisionService, TransferDecisionService>();
        services.AddScoped<ITransferListService, TransferListService>();
        services.AddScoped<ITrezorImportService, TrezorImportService>();
        services.AddScoped<ITrezorLedger, TrezorLedger>();
        services.AddScoped<ITrading212Store, Trading212Store>();
        services.AddScoped<ITrading212EventService, Trading212EventService>();
        services.AddScoped<IWalletAddressService, WalletAddressService>();
        services.AddScoped<IWalletDownloadService, WalletDownloadService>();
    }

    /// <summary>
    /// The background downloads; the build-time OpenAPI generation leaves it out.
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

        services
            .AddOptions<Trading212Options>()
            .ValidateOnStart();

        services.AddHostedService<Trading212DownloadWorker>();

        services
            .AddOptions<WalletOptions>()
            .ValidateOnStart();

        services.AddHostedService<WalletDownloadWorker>();

        return services;
    }
}
