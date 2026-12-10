namespace EvilBrains.EvilStock.Api.Contract.Investments;

public sealed record ExchangeCandidateItem
{
    public required Guid TransactionId { get; init; }

    public required DateOnly Day { get; init; }

    public required string Portfolio { get; init; }

    public required string Symbol { get; init; }
}
