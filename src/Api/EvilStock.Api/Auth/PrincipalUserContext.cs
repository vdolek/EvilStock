using System.Security.Claims;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.AspNetCore.Http;

namespace EvilBrains.EvilStock.Api.Auth;

/// <summary>
/// The signed-in user of the request, or the user a background step entered.
/// </summary>
internal sealed class PrincipalUserContext(IHttpContextAccessor httpContextAccessor) : IUserContext
{
    private Guid? entered;

    public Guid UserId => this.UserIdOrDefault ?? throw new InvalidOperationException("There is no signed-in user.");

    public Guid? UserIdOrDefault
    {
        get
        {
            if (this.entered is { } userId)
                return userId;

            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(AuthClaims.Subject);

            return Guid.TryParse(value, CultureInfo.InvariantCulture, out var subject) ? subject : null;
        }
    }

    public IDisposable Enter(Guid userId)
    {
        var previous = this.entered;
        this.entered = userId;

        return new Exit(this, previous);
    }

    private sealed class Exit(PrincipalUserContext context, Guid? previous) : IDisposable
    {
        public void Dispose()
        {
            context.entered = previous;
        }
    }
}
