using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Business.Auth;

public sealed record JwtOptions
{
    [Required]
    public required string Issuer { get; init; }

    [Required]
    public required string Audience { get; init; }

    [Range(typeof(TimeSpan), "00:01:00", "01:00:00")]
    public required TimeSpan AccessTokenExpiration { get; init; }

    // HS256 refuses a key under 256 bits at signing time, which would be the first sign-in.
    [Required]
    [MinLength(32)]
    public required string Key { get; init; }
}
