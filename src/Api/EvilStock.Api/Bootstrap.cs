using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Api.Auth;
using EvilBrains.EvilStock.Api.HealthChecks;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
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
                KeepJsonOnly(options);
                options.ModelBinderProviders.Insert(0, new EnumNameBinderProvider(options));
            })
            .AddApplicationPart(typeof(Bootstrap).Assembly)
            .AddJsonOptions(static options =>
            {
                options.JsonSerializerOptions.Converters.Add(EnumNames());
                options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            });

        // The OpenAPI schemas follow these options, not the controllers' ones.
        services.ConfigureHttpJsonOptions(static options =>
        {
            options.SerializerOptions.Converters.Add(EnumNames());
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

            // A nullable enum property must not put null among the enum's values; the property states it.
            options.AddSchemaTransformer(static (schema, _, _) =>
            {
                schema.Enum?.Remove(null!);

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

    /// <summary>
    /// An enum travels as its name; a number is refused.
    /// </summary>
    private static JsonStringEnumConverter EnumNames()
    {
        return new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false);
    }

    private static void KeepJsonOnly(MvcOptions options)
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
    }

    /// <summary>
    /// The access token comes from the cookie or an Authorization header.
    /// </summary>
    public static IServiceCollection AddEvilStockAuth(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddHttpContextAccessor();
        services.AddScoped<IUserContext, PrincipalUserContext>();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<AuthOptions>>(ConfigureJwtBearer);

        // Default deny: an endpoint without an attribute requires a signed-in user; open ones say [AllowAnonymous].
        services
            .AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    public static IEndpointRouteBuilder MapEvilStockApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();

        // The literal segment outranks the host's index.html fallback. Anonymous, so an unknown path is 404 to anyone.
        endpoints.MapFallback("/api/{**path}", NotFound).AllowAnonymous();

        // Liveness runs no check: the process answering is the signal.
        endpoints.MapHealthChecks(HealthCheckPaths.Live, new HealthCheckOptions { Predicate = static _ => false }).AllowAnonymous();

        endpoints.MapHealthChecks(
            HealthCheckPaths.Ready,
            new HealthCheckOptions
            {
                Predicate = static check => check.Tags.Contains(HealthCheckTags.Ready),
                ResponseWriter = HealthCheckResponseWriter.Write,

                // Degraded is 200 by default, which would keep an instance in rotation on a partial failure.
                ResultStatusCodes = { [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable },
            })
            .AllowAnonymous();

        // Anonymous, so a deployment is checked without an account.
        endpoints.MapGet("/version", static () => BuildVersion.Current)
            .WithName("GetVersion")
            .WithTags("Version")
            .AllowAnonymous();

        return endpoints;
    }

    public static IEndpointRouteBuilder MapEvilStockApiReference(this IEndpointRouteBuilder endpoints, string path)
    {
        endpoints.MapOpenApi().AllowAnonymous();
        endpoints.MapScalarApiReference(path).AllowAnonymous();

        return endpoints;
    }

    private static void ConfigureJwtBearer(JwtBearerOptions options, IOptions<AuthOptions> auth)
    {
        var jwt = auth.Value.Jwt;

        // Off, or "sub" arrives under a WS-Federation URI.
        options.MapInboundClaims = false;

        var parameters = options.TokenValidationParameters;
        parameters.ValidIssuer = jwt.Issuer;
        parameters.ValidAudience = jwt.Audience;
        parameters.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));
        parameters.ValidAlgorithms = [SecurityAlgorithms.HmacSha256];
        // Instances' clocks differ by a little; the token's nbf is its issuing instance's now.
        parameters.ClockSkew = TimeSpan.FromSeconds(5);
        parameters.NameClaimType = AuthClaims.Email;

        // The browser sends the token as a cookie; a caller with an Authorization header keeps using that.
        options.Events = new()
        {
            OnMessageReceived = static context =>
            {
                // Another scheme, such as Basic added by a proxy, leaves the cookie in charge.
                var authorization = context.Request.Headers.Authorization.ToString();
                if (!authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    context.Token = AuthCookies.Read(context.Request, AuthCookies.Access);

                return Task.CompletedTask;
            },

            // A sign-out or a password change ends the session at once, not when its access token expires.
            OnTokenValidated = static async context =>
            {
                // An endpoint open to anybody, such as a static file, needs no session.
                var endpoint = context.HttpContext.GetEndpoint();
                if (endpoint is null || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                    return;

                var sessionId = context.Principal?.FindFirstValue(AuthClaims.AuthSessionId);
                var auth = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();

                if (!Guid.TryParse(sessionId, CultureInfo.InvariantCulture, out var id)
                    || !await auth.IsSessionActive(id, context.HttpContext.RequestAborted))
                {
                    context.Fail("The session has ended.");
                }
            },
        };
    }
}
