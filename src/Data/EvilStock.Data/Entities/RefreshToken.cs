using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// One link of a sign-in's rotation chain; every link of one sign-in shares <see cref="AuthSessionId"/>.
/// </summary>
[Index(nameof(TokenHash), IsUnique = true)]
[Index(nameof(AuthSessionId))]
public sealed record RefreshToken
{
    public const int UserAgentMaxLength = 256;

    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public User? User { get; init; }

    public Guid AuthSessionId { get; init; }

    /// <summary>
    /// SHA-256 of the token, hex.
    /// </summary>
    [MaxLength(64)]
    public required string TokenHash { get; init; }

    public DateTime Expires { get; init; }

    /// <summary>
    /// The ceiling of the whole chain, fixed at sign-in.
    /// </summary>
    public DateTime SessionExpires { get; init; }

    public DateTime? RevokedAt { get; init; }

    /// <summary>
    /// Revoked because a successor replaced it, as opposed to a sign-out or a password change.
    /// </summary>
    public bool Rotated { get; init; }

    [MaxLength(45)]
    public string? CreatedByIp { get; init; }

    [MaxLength(UserAgentMaxLength)]
    public string? UserAgent { get; init; }

    public DateTime Created { get; init; }
}
