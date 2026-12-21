using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EvilBrains.EvilStock.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A public address of a Trezor account on a network, in the network's canonical form; on Bitcoin the public key of
/// the account, which the deployment with a key stores encrypted.
/// </summary>
[Index(nameof(UserId), nameof(Network), nameof(Address), IsUnique = true)]
public sealed record WalletAddress : IUserEntity
{
    public const int AddressMaxLength = 128;

    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid AccountId { get; init; }

    public Account? Account { get; init; }

    public WalletNetwork Network { get; init; }

    /// <summary>
    /// On Bitcoin with <see cref="EncryptedKey"/>, the SHA-256 of the key, hex.
    /// </summary>
    [MaxLength(AddressMaxLength)]
    public required string Address { get; init; }

    /// <summary>
    /// The Bitcoin account key, encrypted with the key of the sources and bound to the row's id.
    /// </summary>
    public byte[]? EncryptedKey { get; init; }

    /// <summary>
    /// Where the last download of the address stopped, in the form its network's reader keeps; none before the first.
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? Cursor { get; init; }

    public DateTime Created { get; init; }
}
