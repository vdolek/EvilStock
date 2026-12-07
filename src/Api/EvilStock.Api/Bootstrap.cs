using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Api.HealthChecks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace EvilBrains.EvilStock.Api;

public static class Bootstrap
{
    // A RequestDelegate: a minimal-API handler would have to bind the unused {**path}.
    private static readonly RequestDelegate NotFound = static async context =>
    {
        await Results
            .Problem(detail: "No API endpoint matches the requested path.", statusCode: StatusCodes.Status404NotFound, title: "Not Found")
            .ExecuteAsync(context);
    };

    public static IServiceCollection AddEvilStockApi(this IServiceCollection services)
    {
        services
            .AddControllers(static options =>
            {
                // JSON only, so the OpenAPI document lists one media type per body.
                options.OutputFormatters.RemoveType<StringOutputFormatter>();

                var output = options.OutputFormatters
                    .OfType<SystemTextJsonOutputFormatter>()
                    .Single();
                output.SupportedMediaTypes.Remove("text/json");

                var input = options.InputFormatters
                    .OfType<SystemTextJsonInputFormatter>()
                    .Single();
                input.SupportedMediaTypes.Remove("text/json");
                input.SupportedMediaTypes.Remove("application/*+json");
            })
            .AddApplicationPart(typeof(Bootstrap).Assembly)
            .AddJsonOptions(static options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            });

        // The OpenAPI schemas follow these options, not the controllers' ones.
        services.ConfigureHttpJsonOptions(static options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
        });

        // 3.1: the generated client's parser rejects the default 3.2.
        services.AddOpenApi(static options =>
        {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;

            // The generated client names its calls after the operation id; an action name is unique across the API.
            options.AddOperationTransformer(static (operation, context, _) =>
            {
                if (context.Description.ActionDescriptor is ControllerActionDescriptor action)
                    operation.OperationId = action.ActionName;

                return Task.CompletedTask;
            });

            options.AddDocumentTransformer(static (document, _, _) =>
            {
                document.Info.Title = "EvilStock API";

                return Task.CompletedTask;
            });
        });

        return services;
    }

    public static IEndpointRouteBuilder MapEvilStockApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();

        // The literal segment outranks the host's index.html fallback.
        endpoints.MapFallback("/api/{**path}", NotFound);

        // Liveness runs no check: the process answering is the signal.
        endpoints.MapHealthChecks(HealthCheckPaths.Live, new HealthCheckOptions { Predicate = static _ => false });

        endpoints.MapHealthChecks(
            HealthCheckPaths.Ready,
            new HealthCheckOptions
            {
                Predicate = static check => check.Tags.Contains(HealthCheckTags.Ready),
                ResponseWriter = HealthCheckResponseWriter.Write,

                // Degraded is 200 by default, which would keep an instance in rotation on a partial failure.
                ResultStatusCodes = { [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable },
            });

        return endpoints;
    }

    public static IEndpointRouteBuilder MapEvilStockApiReference(this IEndpointRouteBuilder endpoints, string path)
    {
        endpoints.MapOpenApi();
        endpoints.MapScalarApiReference(path);

        return endpoints;
    }
}
