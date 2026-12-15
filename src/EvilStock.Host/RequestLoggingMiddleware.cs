using System.Diagnostics;
using System.Security.Claims;
using EvilBrains.EvilStock.Business.Auth;

namespace EvilBrains.EvilStock.Host;

/// <summary>
/// Logs every API request once it is answered and adds the caller to its server span.
/// </summary>
internal sealed class RequestLoggingMiddleware(RequestDelegate next, TimeProvider clock, ILogger<RequestLoggingMiddleware> logger)
{
    public const string ApiPath = "/api";

    public async Task Invoke(HttpContext context)
    {
        var started = clock.GetTimestamp();

        await next(context);

        var elapsed = clock.GetElapsedTime(started);
        var request = context.Request;
        var statusCode = context.Response.StatusCode;
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? request.Path.Value;
        var userId = context.User.FindFirstValue(AuthClaims.Subject);

        // The server span takes these tags before the forwarded headers apply and before sign-in.
        var activity = Activity.Current;
        activity?.SetTag("client.address", context.Connection.RemoteIpAddress?.ToString());
        activity?.SetTag("url.scheme", request.Scheme);
        activity?.SetTag("enduser.id", userId);

        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["UserId"] = userId };

        foreach (var (key, value) in request.RouteValues)
        {
            if (key is not ("controller" or "action"))
                properties[char.ToUpperInvariant(key[0]) + key[1..]] = value;
        }

        using var scope = logger.BeginScope(properties);

        logger.Log(
            Level(statusCode),
            "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs} ms",
            request.Method,
            route,
            statusCode,
            (long)elapsed.TotalMilliseconds);
    }

    private static LogLevel Level(int statusCode)
    {
        return statusCode switch
        {
            >= 500 => LogLevel.Error,
            >= 400 => LogLevel.Warning,
            _ => LogLevel.Information,
        };
    }
}
