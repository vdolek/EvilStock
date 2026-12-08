using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

[Index(nameof(AccountId), nameof(Name), IsUnique = true)]
public sealed record Portfolio
{
    [Key]
    public Guid Id { get; init; }

    public Guid AccountId { get; init; }

    public Account? Account { get; init; }

    [MaxLength(InvestmentName.MaxLength)]
    public required string Name { get; init; }

    public DateTime Created { get; init; }
}
