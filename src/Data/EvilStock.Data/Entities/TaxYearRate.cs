using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// The rate kind the user chose for a tax year.
/// </summary>
[PrimaryKey(nameof(UserId), nameof(Year))]
public sealed record TaxYearRate : IUserEntity
{
    public Guid UserId { get; init; }

    public int Year { get; init; }

    public TaxRateKind Kind { get; init; }
}
