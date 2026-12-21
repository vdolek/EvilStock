using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A tag of a portfolio; it goes with either of them.
/// </summary>
[PrimaryKey(nameof(TagId), nameof(PortfolioId))]
public sealed record PortfolioTag : IUserEntity
{
    public Guid UserId { get; init; }

    public Guid TagId { get; init; }

    public Tag? Tag { get; init; }

    public Guid PortfolioId { get; init; }

    public Portfolio? Portfolio { get; init; }
}
