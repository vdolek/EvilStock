using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

[Index(nameof(Email), IsUnique = true)]
public sealed record User
{
    [Key]
    public Guid Id { get; init; }

    /// <summary>
    /// Normalized by <see cref="UserEmail.Normalize"/>.
    /// </summary>
    [MaxLength(UserEmail.MaxLength)]
    public required string Email { get; init; }

    [MaxLength(256)]
    public required string PasswordHash { get; init; }

    public int FailedLoginAttempts { get; init; }

    public DateTime? LockoutEnd { get; init; }

    public DateTime Created { get; init; }
}
