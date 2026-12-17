using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Accounts;

public sealed record AccountItem
{
    public required Guid Id { get; init; }

    public required Platform Platform { get; init; }

    public required string Name { get; init; }

    /// <summary>
    /// Of an employee shares account.
    /// </summary>
    public AccountShareItem? Share { get; init; }

    /// <summary>
    /// By name.
    /// </summary>
    public required IReadOnlyList<PortfolioItem> Portfolios { get; init; }
}
