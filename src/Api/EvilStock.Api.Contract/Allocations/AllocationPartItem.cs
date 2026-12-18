using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Allocations;

/// <summary>
/// One part of the allocation. <c>Key</c> stays the same for the part within its dimension: the kind, the symbol of the
/// currency (<c>Crypto</c> for every coin), the platform, the id of the account, of the portfolio or of the tag
/// (<c>untagged</c> for the portfolios without one), or the key of the asset.
/// </summary>
public sealed record AllocationPartItem
{
    public required string Key { get; init; }

    /// <summary>
    /// Of a kind, of an asset and of a currency: <c>Currency</c>, or <c>Crypto</c> for every coin.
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
    /// The name of a portfolio, a tag, an asset or a currency; none for the portfolios without a tag and for crypto.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// Of an asset and of a currency.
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
