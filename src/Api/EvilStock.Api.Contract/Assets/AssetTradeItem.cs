using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Assets;

/// <summary>
/// A buy or a sale, at its value of the day.
/// </summary>
public sealed record AssetTradeItem
{
    public required DateOnly Day { get; init; }

    public required Guid PortfolioId { get; init; }

    public required string Portfolio { get; init; }

    public required JournalKind Kind { get; init; }

    public required decimal Quantity { get; init; }

    /// <summary>
    /// Of one piece.
    /// </summary>
    public required decimal Price { get; init; }

    /// <summary>
    /// The cash paid or received.
    /// </summary>
    public required decimal Amount { get; init; }

    /// <summary>
    /// What a sale realized.
    /// </summary>
    public decimal? Realized { get; init; }
}
