namespace EvilBrains.EvilStock.Business.Auth;

public sealed record ClientInfo
{
    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }
}
