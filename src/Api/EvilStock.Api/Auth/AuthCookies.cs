using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace EvilBrains.EvilStock.Api.Auth;

/// <summary>
/// The tokens live in HttpOnly <c>__Host-</c> cookies, so page script never sees them.
/// </summary>
public static class AuthCookies
{
    public const string Access = "__Host-evilstock-access";

    public const string Refresh = "__Host-evilstock-refresh";

    /// <summary>
    /// Outlives a sign-out: it says the browser signed in before, not that it is signed in.
    /// </summary>
    public const string KnownDevice = "__Host-evilstock-device";

    /// <summary>
    /// Reads a cookie by its exact name. <c>Request.Cookies</c> ignores case, so a sibling subdomain could plant
    /// <c>__HOST-…</c>, which a browser does not hold to the prefix, and have it read as the real one.
    /// </summary>
    public static string? Read(HttpRequest request, string name)
    {
        if (!CookieHeaderValue.TryParseList(request.Headers.Cookie, out var cookies))
            return null;

        // A host-only cookie exists once per name; a second one was planted, and neither is trusted.
        var matches = cookies
            .Where(cookie => cookie.Name.Equals(name, StringComparison.Ordinal))
            .Take(2)
            .ToList();

        return matches is [{ Value.Length: > 0 } only] ? only.Value.ToString() : null;
    }

    public static CookieOptions Options(TimeSpan? maxAge)
    {
        // A browser drops a cookie on delete only when these attributes match the ones it was set with.
        return new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
            Path = "/",
            MaxAge = maxAge,
        };
    }
}
