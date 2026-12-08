using EvilBrains.EvilStock.Api.Auth;

namespace EvilBrains.EvilStock.Tests.Auth;

internal static class AuthCookieReader
{
    /// <summary>
    /// The refresh token a response set, read from its <c>Set-Cookie</c> header.
    /// </summary>
    public static string RefreshToken(HttpResponseMessage response)
    {
        const string prefix = AuthCookies.Refresh + "=";

        var header = response.Headers
            .GetValues("Set-Cookie")
            .Single(static value => value.StartsWith(prefix, StringComparison.Ordinal));

        return header[prefix.Length..header.IndexOf(';', StringComparison.Ordinal)];
    }
}
