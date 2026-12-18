namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A part of an allocation made of whole portfolios: a platform, an account, a portfolio or a tag.
/// </summary>
public sealed record AllocationGroup(string Key, IReadOnlySet<Guid> PortfolioIds);
