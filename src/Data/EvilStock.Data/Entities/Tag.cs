using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A name that groups portfolios on the overview.
/// </summary>
[Index(nameof(UserId), nameof(Name), IsUnique = true)]
public sealed record Tag : IUserEntity
{
    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    [MaxLength(TagName.MaxLength)]
    public required string Name { get; init; }

    public List<PortfolioTag> Portfolios { get; init; } = [];

    public DateTime Created { get; init; }
}
