using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A browser the user signed in from; its sign-in skips the e-mail's ceiling of failed passwords.
/// </summary>
[Index(nameof(TokenHash), IsUnique = true)]
public sealed record KnownDevice
{
    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public User? User { get; init; }

    /// <summary>
    /// SHA-256 of the token, hex.
    /// </summary>
    [MaxLength(64)]
    public required string TokenHash { get; init; }

    public DateTime Expires { get; init; }

    public DateTime Created { get; init; }
}
