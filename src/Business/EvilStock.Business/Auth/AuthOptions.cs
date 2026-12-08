using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;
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

    public sealed record RefreshTokenOptions
    {
        [Range(typeof(TimeSpan), "00:05:00", "365.00:00:00")]
        public required TimeSpan Expiration { get; init; }

        [Range(typeof(TimeSpan), "00:05:00", "365.00:00:00")]
        public required TimeSpan SessionExpiration { get; init; }
    }

    public sealed record LockoutOptions
    {
        [Range(1, 100)]
        public required int MaxFailedAttempts { get; init; }

        [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
        public required TimeSpan Duration { get; init; }

        /// <summary>
        /// Failures from every client together that lock the e-mail for every client.
        /// </summary>
        [Range(1, 100_000)]
        public required int MaxFailedAttemptsPerEmail { get; init; }

        [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
        public required TimeSpan EmailDuration { get; init; }
    }

    /// <summary>
    /// The user created when none exists. Blank counts as unset: compose's <c>${VAR:-}</c> hands over an empty string.
    /// </summary>
    public sealed record SeedOptions
    {
        [EmailAddress]
        [StringLength(UserEmail.MaxLength)]
        public string? Email
        {
            get;
            init => field = Unset(value);
        }

        [StringLength(UserPassword.MaxLength, MinimumLength = UserPassword.MinLength)]
        public string? Password
        {
            get;
            init => field = Unset(value);
        }

        private static string? Unset(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }
}
