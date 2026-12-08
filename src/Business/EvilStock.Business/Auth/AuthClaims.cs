namespace EvilBrains.EvilStock.Business.Auth;

public static class AuthClaims
{
    public const string Subject = "sub";

    public const string Email = "email";

    /// <summary>
    /// Shared by every access token of one sign-in, so a password change can keep the current sign-in.
    /// </summary>
    public const string AuthSessionId = "sid";
}
