using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Portu;

/// <summary>
/// A stored transaction: the units of its fund, or else its cash.
/// </summary>
public sealed record PortuMissingRowItem
{
    public required DateOnly Day { get; init; }

    public required TransactionKind Kind { get; init; }

    public required string Portfolio { get; init; }

    public string? Symbol { get; init; }

    public decimal? Quantity { get; init; }

    public decimal? Amount { get; init; }

    public string? Currency { get; init; }
}
