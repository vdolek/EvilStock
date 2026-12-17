using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Assets;

/// <summary>
/// One portfolio's part of an asset, in CZK, as the asset's own values.
/// </summary>
public sealed record AssetPortfolioItem
{
    public required Guid PortfolioId { get; init; }

    public required string Name { get; init; }

    public required Platform Platform { get; init; }

    public required string Account { get; init; }

    public required decimal Quantity { get; init; }

    public decimal? Value { get; init; }

    public decimal? Cost { get; init; }

    public decimal? AverageCost { get; init; }

    public decimal? Unrealized { get; init; }

    public required decimal Realized { get; init; }

    public required decimal Income { get; init; }

    public decimal? Profit { get; init; }
}
