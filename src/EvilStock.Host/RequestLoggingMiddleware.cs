using System.Diagnostics;
using System.Security.Claims;
using System.Text.RegularExpressions;
using EvilBrains.EvilStock.Business.Auth;
using Microsoft.AspNetCore.Diagnostics;

namespace EvilBrains.EvilStock.Host;

/// <summary>
/// Logs every API request and every server error once it is answered and adds the caller to its server span.
/// </summary>
internal sealed partial class RequestLoggingMiddleware(RequestDelegate next, TimeProvider clock, ILogger<RequestLoggingMiddleware> logger)
{
    public const string ApiPath = "/api";

    // A signed-out caller picks the method, the path and the route values; an entry keeps their start only.
    private const int MaxValueLength = 200;

    /// <summary>
    /// None leaves no entry.
    /// </summary>
    public static LogLevel Level(PathString path, int statusCode)
    {
        if (statusCode >= 500)
            return LogLevel.Error;

        if (!path.StartsWithSegments(ApiPath, StringComparison.OrdinalIgnoreCase))
            return LogLevel.None;

        return statusCode >= 400 ? LogLevel.Warning : LogLevel.Information;
    }

    public async Task Invoke(HttpContext context)
    {
        var started = clock.GetTimestamp();

        // An exception that escapes the exception handler, such as one after the response started, answers 500.
        var statusCode = StatusCodes.Status500InternalServerError;

        try
        {
            await next(context);

            statusCode = context.Response.StatusCode;
        }
        finally
        {
            this.Log(context, statusCode, clock.GetElapsedTime(started));
        }
    }

    private void Log(HttpContext context, int statusCode, TimeSpan elapsed)
    {
        var request = context.Request;
        var level = Level(request.Path, statusCode);
        if (level == LogLevel.None)
            return;

        // The exception handler clears the endpoint and the route values before it answers.
        var failure = context.Features.Get<IExceptionHandlerFeature>();
        var endpoint = failure?.Endpoint ?? context.GetEndpoint();
        var routeValues = failure?.RouteValues ?? request.RouteValues;
        var route = (endpoint as RouteEndpoint)?.RoutePattern.RawText ?? ToLogValue(request.Path.Value);
        var userId = context.User.FindFirstValue(AuthClaims.Subject);

        // The server span takes these tags before the forwarded headers apply and before sign-in.
        var activity = Activity.Current;
        activity?.SetTag("client.address", context.Connection.RemoteIpAddress?.ToString());
        activity?.SetTag("url.scheme", request.Scheme);
        activity?.SetTag("enduser.id", userId);

        var properties = new Dictionary<string, object?>(StringComparer.Ordinal) { ["UserId"] = userId };

        foreach (var (key, value) in routeValues)
        {
            if (key is not ("controller" or "action"))
                properties[char.ToUpperInvariant(key[0]) + key[1..]] = value is string text ? ToLogValue(text) : value;
        }

        using var scope = logger.BeginScope(properties);

        logger.Log(
            level,
            "HTTP {Method} {Route} responded {StatusCode} in {ElapsedMs} ms",
            ToLogValue(request.Method),
            route,
            statusCode,
            (long)elapsed.TotalMilliseconds);
    }

    /// <summary>
    /// The start of the value without control characters, so that a caller cannot forge another entry.
    /// </summary>
    private static string? ToLogValue(string? value)
    {
        var start = value is { Length: > MaxValueLength } ? value[..MaxValueLength] : value;

        return start is null ? null : ControlCharacters.Replace(start, " ");
    }

    // The Unicode line and paragraph separators are not control characters.
    [GeneratedRegex(@"[\p{Cc}\u2028\u2029]+", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex ControlCharacters { get; }
}
