using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

[Index(nameof(Platform), nameof(Name), IsUnique = true)]
public sealed record Account
{
    [Key]
    public Guid Id { get; init; }

    public Platform Platform { get; init; }

    [MaxLength(InvestmentName.MaxLength)]
    public required string Name { get; init; }

    public ICollection<Portfolio> Portfolios { get; init; } = [];

    public DateTime Created { get; init; }
}
