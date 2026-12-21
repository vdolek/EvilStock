using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

[Index(nameof(UserId), nameof(Platform), nameof(Name), IsUnique = true)]
public sealed record Account : IUserEntity
{
    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Platform Platform { get; init; }

    [MaxLength(InvestmentName.MaxLength)]
    public required string Name { get; init; }

    /// <summary>
    /// The stock an employee shares account holds; no other account has one.
    /// </summary>
    public Guid? ShareAssetId { get; init; }

    public Asset? ShareAsset { get; init; }

    public ICollection<Portfolio> Portfolios { get; init; } = [];

    public DateTime Created { get; init; }
}
