using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

[Index(nameof(AccountId), nameof(Name), IsUnique = true)]
[Index(nameof(AccountId), nameof(ExternalId), IsUnique = true)]
public sealed record Portfolio : IUserEntity
{
    public const int ExternalIdMaxLength = 64;

    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid AccountId { get; init; }

    public Account? Account { get; init; }

    [MaxLength(InvestmentName.MaxLength)]
    public required string Name { get; init; }

    /// <summary>
    /// What the source names the portfolio by, such as the id of a Trading 212 Pie.
    /// </summary>
    [MaxLength(ExternalIdMaxLength)]
    public string? ExternalId { get; init; }

    public DateTime Created { get; init; }
}
