namespace EvilBrains.EvilStock.Business.Auth;

/// <summary>
/// What a sign-in or a refresh issues; the controller puts both tokens in cookies.
/// </summary>
public sealed record AuthSession
{
    public required string AccessToken { get; init; }

    public required DateTime AccessTokenExpires { get; init; }

    public required string RefreshToken { get; init; }

    public required DateTime RefreshTokenExpires { get; init; }

    public required string Email { get; init; }

    /// <summary>
    /// The token of the known device a sign-in issues; a refresh issues none.
    /// </summary>
    public string? KnownDevice { get; init; }

    public DateTime? KnownDeviceExpires { get; init; }
}
