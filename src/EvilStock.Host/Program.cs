using System.Reflection;
using EvilBrains.EvilStock.Api;
using EvilBrains.EvilStock.Api.HealthChecks;
using EvilBrains.EvilStock.Business;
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

const string apiReferencePath = "/scalar";

builder.Services
    .AddOptions<HostingOptions>()
    .BindConfiguration(HostingOptions.Section)
    .ValidateOnStart();

builder.Services.AddSingleton<IValidateOptions<HostingOptions>, HostingOptionsValidator>();

builder.Services
    .AddOptions<DatabaseOptions>()
    .BindConfiguration(DatabaseOptions.Section)
    .ValidateOnStart();

builder.Services.AddEvilStockData();

if (!generatingOpenApi)
{
    builder.Services
        .AddOptions<DataOptions>()
        .ValidateOnStart();
}

builder.Services.AddEvilStockBusiness();
builder.Services.AddEvilStockApi();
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

if (!builder.Environment.IsDevelopment())
    builder.Services.Configure<ConsoleLoggerOptions>(static options => options.FormatterName = ConsoleFormatterNames.Json);

// The exporter reads every setting from the standard OTEL_* variables.
var otlp = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);
var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("evilstock", serviceVersion: version))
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
                .SetSampler(new HealthCheckSampler())
                .AddSource("Microsoft.AspNetCore")
                .AddSource("System.Net.Http")
                .AddNpgsql();

            if (otlp)
                tracing.AddOtlpExporter();
        });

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

if (hosting.BehindReverseProxy)
    app.UseForwardedHeaders();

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

app.MapStaticAssets();
app.MapEvilStockApi();

if (app.Environment.IsDevelopment())
    app.MapEvilStockApiReference(apiReferencePath);

app.MapFallbackToFile("index.html");

await app.RunAsync();
