using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// Failed passwords for one e-mail from one client, known to be a user's or not.
/// </summary>
[PrimaryKey(nameof(EmailHash), nameof(Client))]
[Index(nameof(LastFailure))]
public sealed record LoginFailure
{
    public const int ClientMaxLength = 64;

    /// <summary>
    /// SHA-256 of the e-mail normalized by <see cref="UserEmail.Normalize"/>: whatever was typed stays unreadable.
    /// </summary>
    [MaxLength(64)]
    public required string EmailHash { get; init; }

    [MaxLength(ClientMaxLength)]
    public required string Client { get; init; }

    public int FailedAttempts { get; init; }

    public DateTime? LockoutEnd { get; init; }

    /// <summary>
    /// The latest failure; in the partition of every client the first failure of the current count.
    /// </summary>
    public DateTime LastFailure { get; init; }
}
