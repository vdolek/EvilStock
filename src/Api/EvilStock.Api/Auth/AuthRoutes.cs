namespace EvilBrains.EvilStock.Api.Auth;

public static class AuthRoutes
{
    public const string Path = "/api/auth";

    public const string LoginPath = Path + "/login";

    public const string RefreshPath = Path + "/refresh";

    public const string SignedInUserPath = Path + "/me";
}
