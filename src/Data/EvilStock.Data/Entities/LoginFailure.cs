using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// Failed passwords for one e-mail from one client, known to be a user's or not.
/// </summary>
[PrimaryKey(nameof(Email), nameof(Client))]
public sealed record LoginFailure
{
    public const int ClientMaxLength = 64;

    /// <summary>
    /// Normalized by <see cref="UserEmail.Normalize"/>.
    /// </summary>
    [MaxLength(UserEmail.MaxLength)]
    public required string Email { get; init; }

    [MaxLength(ClientMaxLength)]
    public required string Client { get; init; }

    public int FailedAttempts { get; init; }

    public DateTime? LockoutEnd { get; init; }

    public DateTime LastFailure { get; init; }
}
