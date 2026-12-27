using System.Diagnostics;
using System.Reflection;
using System.Threading.RateLimiting;
using EvilBrains.EvilStock.Api;
using EvilBrains.EvilStock.Api.Auth;
using EvilBrains.EvilStock.Api.Controllers;
using EvilBrains.EvilStock.Api.HealthChecks;
using EvilBrains.EvilStock.Business;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Host;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging.Console;
using Microsoft.Extensions.Options;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

// The build-time OpenAPI generation runs this entry point, through to the host's start, without a database.
var entryAssemblyName = Assembly.GetEntryAssembly()?
    .GetName()
    .Name;
var generatingOpenApi = string.Equals(entryAssemblyName, "GetDocument.Insider", StringComparison.Ordinal);

var builder = WebApplication.CreateBuilder(args);

// A file upload raises the limit on its own action; every other request is a small JSON body.
builder.WebHost.ConfigureKestrel(static options => options.Limits.MaxRequestBodySize = 64 * 1024);

const string apiReferencePath = "/scalar";

builder.Services.AddEvilStockHost();
builder.Services.AddEvilStockData();

if (!generatingOpenApi)
{
    builder.Services
        .AddOptions<DataOptions>()
        .ValidateOnStart();

    builder.Services
        .AddOptions<AuthOptions>()
        .ValidateOnStart();

    builder.Services.AddEvilStockPriceDownloads();
}

builder.Services.AddEvilStockBusiness();
builder.Services.AddEvilStockApi();
builder.Services.AddEvilStockAuth();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();

builder.Services
    .AddHealthChecks()
    .AddEvilStockDataHealthChecks(HealthCheckTags.Ready);

builder.Services
    .AddOptions<ForwardedHeadersOptions>()
    .Configure<IOptions<HostingOptions>>(
        static (options, hosting) =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // The proxy is another container, so its address is not loopback; where its range is known, only it is trusted.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();

            foreach (var network in hosting.Value.KnownProxyNetworks)
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));

            // With no known proxy network this is the whole defence: only the proxy's own entry is read.
            options.ForwardLimit = 1;
        });

// Per client address; the account lockout is the other half.
var loginWindow = new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) };
var refreshWindow = new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) };
var authWindow = new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };
// A save or check of a source key calls the source.
var sourceKeyWindow = new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) };
// A stock search or check calls Yahoo, which blocks an address that asks too often.
var stockWindow = new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) };
// A price download asked for by hand calls Yahoo for every asset and benchmark.
var priceDownloadWindow = new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10) };

// Only the /api/auth calls, the writes of source keys, the stock calls and the price downloads asked for by hand;
// nothing else, probes included.
builder.Services.AddRateLimiter(
    options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(
            context =>
            {
                var path = context.Request.Path;
                var address = ClientPartition.Of(context.Connection.RemoteIpAddress);

                // A read changes nothing, and a page of another site could spend the windows with images.
                if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method)) && path.StartsWithSegments(AuthRoutes.Path, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetNoLimiter("unlimited");

                // Ahead of the prefix below, which would otherwise take both.
                if (path.StartsWithSegments(AuthRoutes.LoginPath, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("login|" + address, _ => loginWindow);

                if (path.StartsWithSegments(AuthRoutes.RefreshPath, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("refresh|" + address, _ => refreshWindow);

                if (path.StartsWithSegments(AuthRoutes.Path, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("auth|" + address, _ => authWindow);

                if (!HttpMethods.IsGet(context.Request.Method) && path.StartsWithSegments("/" + SourceKeysController.Path, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("source-keys|" + address, _ => sourceKeyWindow);

                if (path.StartsWithSegments("/" + StocksController.Path, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("stocks|" + address, _ => stockWindow);

                if (HttpMethods.IsPost(context.Request.Method) && path.StartsWithSegments("/" + PriceDownloadsController.Path, StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetFixedWindowLimiter("price-downloads|" + address, _ => priceDownloadWindow);

                return RateLimitPartition.GetNoLimiter("unlimited");
            });

        options.OnRejected = static (context, _) =>
        {
            // Rounded up: truncation would answer a sub-second remainder with "Retry-After: 0".
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

            return ValueTask.CompletedTask;
        };
    });

if (!builder.Environment.IsDevelopment())
    builder.Services.Configure<ConsoleLoggerOptions>(static options => options.FormatterName = ConsoleFormatterNames.Json);

// The exporter reads every setting from the standard OTEL_* variables.
var otlp = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(
        resource => resource
            .AddService("evilstock", serviceVersion: version)
            .AddAttributes([
                new("deployment.environment.name", builder.Environment.EnvironmentName),
                new("host.name", Environment.MachineName),
            ]))
    .WithLogging(
        logging =>
        {
            if (otlp)
                logging.AddOtlpExporter();
        },
        static options =>
        {
            options.IncludeFormattedMessage = true;
            options.IncludeScopes = true;
        })
    .WithTracing(
        tracing =>
        {
            tracing
                .SetSampler(new TraceSampler())
                .AddSource("Microsoft.AspNetCore")
                .AddSource(Spans.SourceName)
                .AddSource("System.Net.Http")
                .AddNpgsql()
                .AddProcessor<OutgoingRequestSpans>();

            if (otlp)
                tracing.AddOtlpExporter();
        });

// An outgoing request carries no trace id, so the sources of one run cannot link its addresses.
DistributedContextPropagator.Current = DistributedContextPropagator.CreateNoOutputPropagator();

var app = builder.Build();

// Resolved ahead of the migrations, so a misconfigured host stops first.
var hostingOptions = app.Services.GetRequiredService<IOptions<HostingOptions>>();
var databaseOptions = app.Services.GetRequiredService<IOptions<DatabaseOptions>>();
var hosting = hostingOptions.Value;
var database = databaseOptions.Value;

if (database.MigrateOnStartup && !generatingOpenApi)
{
    try
    {
        await app.MigrateEvilStockDatabase(CancellationToken.None);
    }
    catch (Exception exception)
    {
        app.Logger.LogCritical(exception, "Database migration failed, the application will not start");

        // Flushes the batching log exporter, which would not ship the entry before the process dies.
        await app.DisposeAsync();

        throw;
    }
}

if (!generatingOpenApi)
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<IAuthService>().SeedUser(CancellationToken.None);
    await scope.ServiceProvider.GetRequiredService<IWalletAddressService>().EncryptBitcoinKeys(CancellationToken.None);
}

if (hosting.BehindReverseProxy)
    app.UseForwardedHeaders();

// Static assets come compressed at build time.
app.UseWhen(
    static context => context.Request.Path.StartsWithSegments(RequestLoggingMiddleware.ApiPath, StringComparison.OrdinalIgnoreCase),
    static branch => branch.UseResponseCompression());

// Outside the exception handler, so a failed request logs the status the handler answered with.
app.UseWhen(
    static context => context.Request.Path.StartsWithSegments(RequestLoggingMiddleware.ApiPath, StringComparison.OrdinalIgnoreCase),
    static branch => branch.UseMiddleware<RequestLoggingMiddleware>());

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
    app.UseHsts();

// Scalar loads from a CDN with an inline script the CSP blocks; the exemption holds only where Scalar is mapped.
app.UseWhen(
    context => !app.Environment.IsDevelopment()
        || !context.Request.Path.StartsWithSegments(apiReferencePath, StringComparison.OrdinalIgnoreCase),
    static branch => branch.UseMiddleware<SecurityHeadersMiddleware>());

if (hosting.HttpsRedirection)
{
    // Probes usually arrive over plain HTTP; a redirect carries no body and counts as a failed probe.
    app.UseWhen(
        static context => !context.Request.Path.StartsWithSegments(HealthCheckPaths.Prefix, StringComparison.OrdinalIgnoreCase),
        static branch => branch.UseHttpsRedirection());
}

// Ahead of routing, rate limiting and authentication: a rejected write signs nobody in.
app.UseMiddleware<CrossSiteWriteMiddleware>();

app.UseRouting();

// Behind the forwarded headers, so a partition is the caller's address rather than the proxy's.
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Anonymous: the sign-in page needs the app's files.
app.MapStaticAssets()
    .AnswerPagesWithIndexHtml()
    .AllowAnonymous();
app.MapEvilStockApi();

if (app.Environment.IsDevelopment())
    app.MapEvilStockApiReference(apiReferencePath);

await app.RunAsync();
