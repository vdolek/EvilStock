using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Business.Auth;

public sealed record RefreshTokenOptions
{
    [Range(typeof(TimeSpan), "00:05:00", "365.00:00:00")]
    public required TimeSpan Expiration { get; init; }

    [Range(typeof(TimeSpan), "00:05:00", "365.00:00:00")]
    public required TimeSpan SessionExpiration { get; init; }
}
