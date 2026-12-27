using System.Diagnostics;
using System.Security.Claims;
using EvilBrains.EvilStock.Api.Auth;
using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Business.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked, "application/problem+json")]
    public async Task<ActionResult<SignedInUser>> Login(
        [FromServices] IAuthService auth,
        [FromServices] TimeProvider timeProvider,
        [FromBody] LoginRequest request,
        CancellationToken token)
    {
        var result = await auth.Login(request.Email, request.Password, this.DescribeClient(), token);

        if (result is AuthSession session)
        {
            // The browser's previous session, if any, ends with the cookie this response replaces.
            if (AuthCookies.Read(this.Request, AuthCookies.Refresh) is { } previous)
                await auth.SignOut(previous, token);

            this.SetCookies(session, timeProvider);
            return this.Ok(Describe(session));
        }

        return result switch
        {
            LoginFailure.InvalidCredentials => this.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials"),

            // A status of its own, so the page can say why without parsing a message.
            LoginFailure.LockedOut => this.Problem(statusCode: StatusCodes.Status423Locked, title: "Account temporarily locked"),
            _ => throw new UnreachableException(),
        };
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, "application/problem+json")]
    public async Task<ActionResult<SignedInUser>> RefreshSession([FromServices] IAuthService auth, [FromServices] TimeProvider timeProvider, CancellationToken token)
    {
        var refreshToken = AuthCookies.Read(this.Request, AuthCookies.Refresh);

        var result = refreshToken is null ? RefreshFailure.Rejected : await auth.Refresh(refreshToken, this.DescribeClient(), token);

        if (result is AuthSession session)
        {
            this.SetCookies(session, timeProvider);
            return this.Ok(Describe(session));
        }

        if (result is RefreshFailure.Raced)
        {
            // The cookie holds, or is about to hold, another tab's replacement; the caller retries.
            return this.Problem(statusCode: StatusCodes.Status409Conflict, title: "Refresh superseded");
        }

        ClearCookies(this.Response);

        return this.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid refresh token");
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout([FromServices] IAuthService auth, CancellationToken token)
    {
        // Anonymous: an expired access token must not stop a sign-out, and the refresh cookie is all it needs.
        if (AuthCookies.Read(this.Request, AuthCookies.Refresh) is { } refreshToken)
            await auth.SignOut(refreshToken, token);

        ClearCookies(this.Response);

        return this.NoContent();
    }

    [HttpPost("logout-everywhere")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public async Task<ActionResult> LogoutEverywhere([FromServices] IAuthService auth, CancellationToken token)
    {
        var userId = Guid.Parse(this.Claim(AuthClaims.Subject), CultureInfo.InvariantCulture);

        await auth.SignOutEverywhere(userId, this.DescribeClient(), token);

        ClearCookies(this.Response);

        return this.NoContent();
    }

    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    public ActionResult<SignedInUser> GetSignedInUser()
    {
        var expires = long.Parse(this.Claim("exp"), CultureInfo.InvariantCulture);

        return new SignedInUser
        {
            Email = this.Claim(AuthClaims.Email),
            AccessTokenExpires = DateTimeOffset.FromUnixTimeSeconds(expires).UtcDateTime,
        };
    }

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked, "application/problem+json")]
    public async Task<ActionResult> ChangePassword([FromServices] IAuthService auth, [FromBody] PasswordChange request, CancellationToken token)
    {
        var userId = Guid.Parse(this.Claim(AuthClaims.Subject), CultureInfo.InvariantCulture);
        var authSessionId = Guid.Parse(this.Claim(AuthClaims.AuthSessionId), CultureInfo.InvariantCulture);

        var outcome = await auth.ChangePassword(userId, authSessionId, request, this.DescribeClient(), token);

        return outcome switch
        {
            PasswordChangeOutcome.Changed => this.NoContent(),
            PasswordChangeOutcome.LockedOut => this.Problem(statusCode: StatusCodes.Status423Locked, title: "Account temporarily locked"),
            PasswordChangeOutcome.WrongCurrentPassword => this.FieldProblem(nameof(PasswordChange.CurrentPassword), "The current password does not match."),
            PasswordChangeOutcome.InvalidNewPassword => this.FieldProblem(nameof(PasswordChange.NewPassword), "The new password does not meet the length rule."),
            _ => throw new UnreachableException(),
        };
    }

    private static SignedInUser Describe(AuthSession session)
    {
        return new() { Email = session.Email, AccessTokenExpires = session.AccessTokenExpires };
    }

    private static void ClearCookies(HttpResponse response)
    {
        response.Cookies.Delete(AuthCookies.Access, AuthCookies.Options(maxAge: null));
        response.Cookies.Delete(AuthCookies.Refresh, AuthCookies.Options(maxAge: null));
    }

    private ActionResult FieldProblem(string field, string error)
    {
        this.ModelState.AddModelError(field, error);

        return this.ValidationProblem(this.ModelState);
    }

    private string Claim(string type)
    {
        return this.User.FindFirstValue(type) ?? throw new InvalidOperationException($"The access token carries no {type} claim");
    }

    private ClientInfo DescribeClient()
    {
        var userAgent = this.Request.Headers.UserAgent.ToString();

        return new()
        {
            IpAddress = this.HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = userAgent.Length == 0 ? null : userAgent,
            KnownDevice = AuthCookies.Read(this.Request, AuthCookies.KnownDevice),
        };
    }

    private void SetCookies(AuthSession session, TimeProvider timeProvider)
    {
        // Max-Age, not Expires: a browser whose clock runs ahead would drop the cookie on arrival.
        var now = timeProvider.GetUtcNow().UtcDateTime;

        this.Response.Cookies.Append(AuthCookies.Access, session.AccessToken, AuthCookies.Options(session.AccessTokenExpires - now));
        this.Response.Cookies.Append(AuthCookies.Refresh, session.RefreshToken, AuthCookies.Options(session.RefreshTokenExpires - now));

        if (session is { KnownDevice: { } device, KnownDeviceExpires: { } expires })
            this.Response.Cookies.Append(AuthCookies.KnownDevice, device, AuthCookies.Options(expires - now));
    }
}
