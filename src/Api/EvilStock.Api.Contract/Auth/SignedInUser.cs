namespace EvilBrains.EvilStock.Api.Contract.Auth;

public sealed record SignedInUser
{
    public required string Email { get; init; }

    /// <summary>
    /// When the access token in the cookie expires; the app refreshes it before then.
    /// </summary>
    public required DateTime AccessTokenExpires { get; init; }
}
