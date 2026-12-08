namespace EvilBrains.EvilStock.Api.Contract.Auth;

public sealed record SignedInUser
{
    public required string Email { get; init; }

    /// <summary>
    /// When the access token in the cookie expires; the first API call after it refreshes the session.
    /// </summary>
    public required DateTime AccessTokenExpires { get; init; }
}
