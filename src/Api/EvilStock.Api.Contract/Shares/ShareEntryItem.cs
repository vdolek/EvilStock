namespace EvilBrains.EvilStock.Api.Contract.Shares;

/// <summary>
/// A vesting or a sale the user entered.
/// </summary>
public sealed record ShareEntryItem
{
    public required Guid Id { get; init; }

    public required DateOnly Day { get; init; }

    public required ShareEntryKind Kind { get; init; }

    public required decimal Quantity { get; init; }

    /// <summary>
    /// Of a sale, in the stock's currency.
    /// </summary>
    public decimal? PricePerShare { get; init; }

    /// <summary>
    /// Of a sale, in the stock's currency.
    /// </summary>
    public decimal? Fee { get; init; }
}
