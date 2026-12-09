namespace EvilBrains.EvilStock.Api.Contract.Accounts;

public sealed record PortfolioItem
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }
}
