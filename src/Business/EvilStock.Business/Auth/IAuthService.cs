using EvilBrains.EvilStock.Api.Contract.Auth;

namespace EvilBrains.EvilStock.Business.Auth;

public interface IAuthService
{
    public Task<LoginResult> Login(string email, string password, ClientInfo client, CancellationToken token);

    public Task<RefreshResult> Refresh(string refreshToken, ClientInfo client, CancellationToken token);

    /// <summary>
    /// Ends the sign-in the refresh token belongs to; an unknown token changes nothing.
    /// </summary>
    public Task SignOut(string refreshToken, CancellationToken token);

    /// <summary>
    /// Ends every other sign-in of the user; the one given keeps going.
    /// </summary>
    public Task<PasswordChangeOutcome> ChangePassword(Guid userId, Guid authSessionId, PasswordChange request, CancellationToken token);

    /// <summary>
    /// Creates the configured user while no user exists; never changes one that does.
    /// </summary>
    public Task SeedUser(CancellationToken token);
}
