using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// How the employee share grants of an account are taxed in a year; the rates are in percent.
/// </summary>
[Index(nameof(AccountId), nameof(Year), IsUnique = true)]
public sealed record ShareTaxYear : IUserEntity
{
    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid AccountId { get; init; }

    public Account? Account { get; init; }

    public int Year { get; init; }

    public ShareTaxMethod Method { get; init; }

    public decimal IncomeTaxRate { get; init; }

    public decimal SocialRate { get; init; }

    public decimal SocialBase { get; init; }

    public decimal HealthRate { get; init; }

    public decimal HealthBase { get; init; }

    public bool AboveSocialMaximum { get; init; }

    public DateTime Created { get; init; }
}
