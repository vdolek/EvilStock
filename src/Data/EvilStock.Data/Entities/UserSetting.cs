using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A setting of the user, as JSON under its name.
/// </summary>
[PrimaryKey(nameof(UserId), nameof(Name))]
public sealed record UserSetting : IUserEntity
{
    public const int NameMaxLength = 64;

    public Guid UserId { get; init; }

    [MaxLength(NameMaxLength)]
    public required string Name { get; init; }

    [Column(TypeName = "jsonb")]
    public required string Value { get; init; }
}
