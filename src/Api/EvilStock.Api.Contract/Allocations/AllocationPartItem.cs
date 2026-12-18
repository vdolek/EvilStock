using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Allocations;

/// <summary>
/// One part of the allocation. <c>Key</c> stays the same for the part within its dimension: the kind, the platform, the
/// id of the account, of the portfolio or of the tag (<c>untagged</c> for the portfolios without one), or the key of the
/// asset.
/// </summary>
public sealed record AllocationPartItem
{
    public required string Key { get; init; }

    /// <summary>
    /// Of a kind and of an asset.
    /// </summary>
    public AssetKind? Kind { get; init; }

    /// <summary>
    /// Of a platform, an account and a portfolio.
    /// </summary>
    public Platform? Platform { get; init; }

    /// <summary>
    /// The name of the account of an account and a portfolio.
    /// </summary>
    public string? Account { get; init; }

    /// <summary>
    /// The name of a portfolio, a tag or an asset; none for the portfolios without a tag.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Of an asset.
    /// </summary>
    public string? Symbol { get; init; }

    /// <summary>
    /// The selected portfolios of a platform, an account or a tag.
    /// </summary>
    public IReadOnlyList<Guid>? PortfolioIds { get; init; }

    /// <summary>
    /// On the last day.
    /// </summary>
    public required decimal Value { get; init; }

    /// <summary>
    /// On each day; only the first parts have them.
    /// </summary>
    public IReadOnlyList<decimal>? Values { get; init; }
}
