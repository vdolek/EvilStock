using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Auth;

public sealed record AuthOptions
{
    public const string Section = "EvilBrains:EvilStock:Auth";

    [Required]
    [ValidateObjectMembers]
    public required JwtOptions Jwt { get; init; }

    [Required]
    [ValidateObjectMembers]
    public required RefreshTokenOptions RefreshToken { get; init; }

    [Required]
    [ValidateObjectMembers]
    public required LockoutOptions Lockout { get; init; }

    [ValidateObjectMembers]
    public SeedOptions? Seed { get; init; }
}
