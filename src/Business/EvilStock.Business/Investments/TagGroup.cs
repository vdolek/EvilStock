namespace EvilBrains.EvilStock.Business.Investments;

/// <summary>
/// A tag with its portfolios; the portfolios without a tag have no id and no name.
/// </summary>
internal sealed record TagGroup(Guid? TagId, string? Name, List<Guid> PortfolioIds);
