namespace EvilBrains.EvilStock.Api.Contract.Investments;

public sealed record PortfolioItem
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }
}
