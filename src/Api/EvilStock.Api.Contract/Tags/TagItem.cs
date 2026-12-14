namespace EvilBrains.EvilStock.Api.Contract.Tags;

public sealed record TagItem
{
    public required Guid Id { get; init; }

    public required string Name { get; init; }

    public required IReadOnlyList<Guid> PortfolioIds { get; init; }
}
