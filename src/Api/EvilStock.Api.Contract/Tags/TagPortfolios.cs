namespace EvilBrains.EvilStock.Api.Contract.Tags;

/// <summary>
/// Every portfolio of the tag; the ones left out lose it.
/// </summary>
public sealed record TagPortfolios
{
    public required IReadOnlyList<Guid> PortfolioIds { get; init; }
}
