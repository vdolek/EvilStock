namespace EvilBrains.EvilStock.Api.Contract.Investments;

public sealed record ExchangeCandidateItem
{
    public required Guid TransactionId { get; init; }

    public required DateOnly Day { get; init; }

    public required string Portfolio { get; init; }

    public required string Symbol { get; init; }

    /// <summary>
    /// The quantity of the coin received.
    /// </summary>
    public required decimal Quantity { get; init; }

    /// <summary>
    /// The value of the day in CZK; none without a price.
    /// </summary>
    public decimal? Value { get; init; }
}
